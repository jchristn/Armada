namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Notification endpoints (AG-5.11) against an in-process listener, and delivery preferences (AG-5.12): the address policy,
    /// secrets in the vault, signed requests, retries, cooldown, dedupe, the test, and how each tier and kind reaches a person.
    /// </summary>
    public sealed class NotificationsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Notifications";
        private const string Tenant = "ten_notify";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("endpoint_fields_checked", "An endpoint needs a name, an http address the policy allows, known events and an existing credential", TestTags.Negative, FieldsAsync),
                Case("secrets_live_in_the_vault", "The signing secret is made in the vault and returned once; rotation replaces it; delete removes it and keeps the credential", TestTags.Positive, SecretsAsync),
                Case("signed_delivery", "A raised event reaches the listener signed, with its event, delivery id and bearer credential", TestTags.Positive, SignedAsync),
                Case("retries_then_fails", "408, 429 and 5xx are tried again on the schedule up to the limit; a 4xx fails at once", TestTags.Negative, RetriesAsync),
                Case("cooldown_dedupe_and_filters", "The same event about the same subject within the cooldown is Suppressed; an occurrence is logged once; severity and subscriptions filter", TestTags.Positive, CooldownAsync),
                Case("test_sends_once", "A test sends one signed test event now and logs it", TestTags.Positive, TestAsync),
                Case("address_checked_at_send", "An address that lost its allowance fails at send time without reaching the listener", TestTags.Negative, SendTimePolicyAsync),
                Case("preferences_resolve", "Kind over tier over default; Notice is held for the brief by default; quiet hours hold a push unless the first tier may break them", TestTags.Positive, PreferencesAsync),
                Case("preferences_checked", "Unknown kinds, time zones and times are refused; stored preferences read back with defaults filled", TestTags.Negative, PreferencesStoredAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Notifications and delivery preferences", cases);
        }

        private static async Task FieldsAsync(Rig rig)
        {
            NotificationEndpointRequest Valid() => new NotificationEndpointRequest { Name = "hook", Url = rig.Listener.Url, Events = new List<string> { "*" } };
            await AssertThrowsAsync<ArgumentException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.Name = " ")), "no name");
            await AssertThrowsAsync<ArgumentException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.Url = "ftp://127.0.0.1/x")), "not http");
            await AssertThrowsAsync<ArgumentException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.Url = "http://user:pw@127.0.0.1:" + rig.Listener.Port + "/")), "a password in the address");
            await AssertThrowsAsync<OutboundUrlRefusedException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.Url = "http://10.9.9.9/hook")), "a private address nobody allowed");
            await AssertThrowsAsync<ArgumentException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.Events = new List<string> { "mission.exploded" })), "an unknown event");
            await AssertThrowsAsync<ArgumentException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.CooldownSeconds = 86401)), "a cooldown too long");
            await AssertThrowsAsync<ArgumentException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.CredentialSecret = "nothing-here")), "a credential that is not in the vault");
            Secret own = await rig.Secrets.CreateAsync(Tenant, "armada-own", SecretKindEnum.SigningKey, "own-value-123456", null, null);
            await AssertThrowsAsync<ArgumentException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Change(Valid(), r => r.CredentialSecret = own.Id)), "a key Armada signs with is not sent anywhere");
            await rig.Secrets.DeleteAsync(Tenant, own.Id);
            AssertEqual(0, (await rig.Secrets.EnumerateAsync(Tenant, new EnumerationQuery())).Objects.Count, "a refused endpoint leaves no secret behind");
            await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Valid());
            await AssertThrowsAsync<DuplicateEntityException>(() => rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, Valid()), "a second endpoint of that name");
        }

        private static async Task SecretsAsync(Rig rig)
        {
            Secret credential = await rig.Secrets.CreateAsync(Tenant, "pager-token", SecretKindEnum.Token, "token-value-123456", null, "usr_notify");
            NotificationEndpointWriteResult created = await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, new NotificationEndpointRequest { Name = "pager", Url = rig.Listener.Url, Events = new List<string> { "freeze.placed" }, CredentialSecret = "pager-token" });
            AssertStartsWith("nep_", created.Endpoint.Id);
            AssertStartsWith(NotificationSigner.SecretPrefix, created.SigningSecret!);
            AssertEqual(credential.Id, created.Endpoint.CredentialSecretId);
            Secret signing = (await rig.Secrets.ReadAsync(Tenant, created.Endpoint.SigningSecretId!))!;
            AssertEqual(SecretKindEnum.WebhookSecret, signing.Kind);
            AssertEqual(created.SigningSecret, await rig.Secrets.ReadValueAsync(signing));
            NotificationEndpoint stored = (await rig.Db.NotificationEndpoints.ReadAsync(Tenant, created.Endpoint.Id))!;
            AssertFalse(System.Text.Json.JsonSerializer.Serialize(stored).Contains(created.SigningSecret!, StringComparison.Ordinal), "the endpoint never carries the secret");
            NotificationEndpointWriteResult kept = await rig.Endpoints.UpdateAsync(TestPeople.Elevated(), stored, new NotificationEndpointRequest { CooldownSeconds = 60 });
            AssertNull(kept.SigningSecret, "a change without rotation returns no secret");
            NotificationEndpointWriteResult rotated = await rig.Endpoints.UpdateAsync(TestPeople.Elevated(), stored, new NotificationEndpointRequest { RotateSecret = true, CredentialSecret = "" });
            AssertNotNull(rotated.SigningSecret);
            AssertTrue(rotated.SigningSecret != created.SigningSecret, "a new secret");
            AssertNull(rotated.Endpoint.CredentialSecretId, "an empty credential removes it");
            AssertEqual(rotated.SigningSecret, await rig.Secrets.ReadValueAsync((await rig.Secrets.ReadAsync(Tenant, stored.SigningSecretId!))!));
            await rig.Endpoints.DeleteAsync(stored);
            AssertNull(await rig.Db.NotificationEndpoints.ReadAsync(Tenant, stored.Id));
            AssertNull(await rig.Secrets.ReadAsync(Tenant, stored.SigningSecretId!), "the signing secret is gone");
            AssertNotNull(await rig.Secrets.ReadAsync(Tenant, credential.Id), "the credential stays");
        }

        private static async Task SignedAsync(Rig rig)
        {
            using MeasurementLog log = new MeasurementLog("armada.notifications.");
            await rig.Secrets.CreateAsync(Tenant, "hook-token", SecretKindEnum.Token, "bearer-value-123456", null, null);
            NotificationEndpointWriteResult created = await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, new NotificationEndpointRequest { Name = "hook", Url = rig.Listener.Url, Events = new List<string> { "freeze.placed" }, CredentialSecret = "hook-token" });
            AssertEqual(1, await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.FreezePlaced, "frz_1")));
            AssertEqual(1, await rig.Dispatcher.SendDueAsync());
            NotificationRequest request = rig.Listener.Requests.Single();
            AssertEqual("freeze.placed", request.EventName);
            AssertEqual("Bearer bearer-value-123456", request.Authorization);
            long now = rig.Clock.GetUtcNow().ToUnixTimeSeconds();
            AssertTrue(NotificationSigner.Verify(created.SigningSecret!, request.Signature, request.Body, now), "the signature checks: " + request.Signature);
            AssertFalse(NotificationSigner.Verify(created.SigningSecret!, request.Signature, request.Body + " ", now), "a changed body does not");
            AssertFalse(NotificationSigner.Verify(created.SigningSecret!, request.Signature, request.Body, now + 3600), "an old signature does not");
            NotificationPayload payload = System.Text.Json.JsonSerializer.Deserialize<NotificationPayload>(request.Body, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
            AssertEqual(request.DeliveryId, payload.Id);
            AssertEqual("frz_1", payload.SubjectId);
            AssertEqual("Critical", payload.Severity);
            NotificationDelivery delivery = (await rig.Db.NotificationDeliveries.ReadAsync(payload.Id))!;
            AssertEqual(NotificationDeliveryStateEnum.Delivered, delivery.State);
            AssertEqual(200, delivery.StatusCode);
            AssertEqual(0, await rig.Dispatcher.SendDueAsync(), "nothing is due again");
            AssertTrue(log.Sum("armada.notifications.attempts.total", "event=freeze.placed", "state=Delivered") >= 1, "the attempt is counted");
        }

        private static async Task RetriesAsync(Rig rig)
        {
            rig.Settings.NotificationEndpoints.MaxAttempts = 3;
            await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, new NotificationEndpointRequest { Name = "hook", Url = rig.Listener.Url, Events = new List<string> { "*" }, CooldownSeconds = 0 });
            rig.Listener.Status = 503;
            await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.MissionFailed, "msn_1"));
            await rig.Dispatcher.SendDueAsync();
            NotificationDelivery first = await OnlyAsync(rig, "msn_1");
            AssertEqual(NotificationDeliveryStateEnum.Pending, first.State);
            AssertEqual(1, first.Attempts);
            AssertEqual(503, first.StatusCode);
            AssertEqual(rig.Clock.GetUtcNow().UtcDateTime + NotificationDispatcher.RetryDelays[0], first.NextAttemptUtc);
            AssertEqual(0, await rig.Dispatcher.SendDueAsync(), "not before its time");
            rig.Clock.Advance(NotificationDispatcher.RetryDelays[0]);
            rig.Listener.Status = 429;
            AssertEqual(1, await rig.Dispatcher.SendDueAsync());
            NotificationDelivery second = await OnlyAsync(rig, "msn_1");
            AssertEqual(rig.Clock.GetUtcNow().UtcDateTime + NotificationDispatcher.RetryDelays[1], second.NextAttemptUtc);
            rig.Clock.Advance(NotificationDispatcher.RetryDelays[1]);
            await rig.Dispatcher.SendDueAsync();
            NotificationDelivery third = await OnlyAsync(rig, "msn_1");
            AssertEqual(NotificationDeliveryStateEnum.Failed, third.State, "the limit of three attempts");
            AssertEqual(3, rig.Listener.Requests.Count);
            AssertEqual(1, rig.Listener.Requests.Select(r => r.DeliveryId).Distinct().Count(), "every retry carries the same delivery id");

            rig.Listener.Status = 404;
            await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.MissionFailed, "msn_2"));
            await rig.Dispatcher.SendDueAsync();
            NotificationDelivery refused = await OnlyAsync(rig, "msn_2");
            AssertEqual(NotificationDeliveryStateEnum.Failed, refused.State, "a 404 is not tried again");
            AssertEqual(1, refused.Attempts);
        }

        private static async Task CooldownAsync(Rig rig)
        {
            NotificationEndpointWriteResult warnings = await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, new NotificationEndpointRequest { Name = "warnings", Url = rig.Listener.Url, Events = new List<string> { "*" }, MinSeverity = NotificationEventSeverityEnum.Critical, CooldownSeconds = 600 });
            await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, new NotificationEndpointRequest { Name = "freezes", Url = rig.Listener.Url, Events = new List<string> { "freeze.placed" }, CooldownSeconds = 600 });
            AssertEqual(0, await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.MissionFailed, "msn_1")), "Warning is below Critical, and the other endpoint does not subscribe");
            AssertEqual(2, await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.FreezePlaced, "frz_1", "freeze:frz_1:1")));
            AssertEqual(0, await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.FreezePlaced, "frz_1", "freeze:frz_1:1")), "the same occurrence is logged once");
            AssertEqual(0, await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.FreezePlaced, "frz_1", "freeze:frz_1:2")), "within the cooldown");
            AssertEqual(2, await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.FreezePlaced, "frz_2", "freeze:frz_2:1")), "another subject");
            EnumerationResult<NotificationDelivery> log = await rig.Db.NotificationDeliveries.EnumerateAsync(warnings.Endpoint.Id, new NotificationDeliveryQuery { MaxResults = 50 });
            AssertEqual(3, log.Objects.Count);
            AssertEqual(1, log.Objects.Count(d => d.State == NotificationDeliveryStateEnum.Suppressed));
            rig.Clock.Advance(TimeSpan.FromSeconds(601));
            AssertEqual(2, await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.FreezePlaced, "frz_1", "freeze:frz_1:3")), "after the cooldown");
        }

        private static async Task TestAsync(Rig rig)
        {
            NotificationEndpointWriteResult created = await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, new NotificationEndpointRequest { Name = "hook", Url = rig.Listener.Url, Events = new List<string> { "freeze.placed" }, Active = false });
            NotificationDelivery delivery = await rig.Dispatcher.TestAsync(created.Endpoint, "usr_notify");
            AssertEqual(NotificationDeliveryStateEnum.Delivered, delivery.State, "a test reaches an inactive endpoint too");
            AssertTrue(delivery.IsTest);
            NotificationRequest request = rig.Listener.Requests.Single();
            AssertEqual(NotificationEventCatalog.Test, request.EventName);
            AssertContains("\"test\":true", request.Body);
            rig.Listener.Status = 500;
            NotificationDelivery failed = await rig.Dispatcher.TestAsync(created.Endpoint, null);
            AssertEqual(NotificationDeliveryStateEnum.Failed, failed.State, "a test is tried once");
            AssertEqual(500, failed.StatusCode);
            AssertEqual(0, await rig.Dispatcher.SendDueAsync(), "nothing waits for a retry");
        }

        private static async Task SendTimePolicyAsync(Rig rig)
        {
            await rig.Endpoints.CreateAsync(TestPeople.Elevated(), Tenant, new NotificationEndpointRequest { Name = "hook", Url = rig.Listener.Url, Events = new List<string> { "*" } });
            await rig.Db.OutboundAllowedNetworks.ReplaceAsync(Tenant, new List<OutboundAllowedNetwork>());
            rig.Policy.Invalidate(Tenant);
            await rig.Dispatcher.RaiseAsync(Occurrence(NotificationEventCatalog.PoolExhausted, "pool"));
            await rig.Dispatcher.SendDueAsync();
            NotificationDelivery delivery = await OnlyAsync(rig, "pool");
            AssertEqual(NotificationDeliveryStateEnum.Failed, delivery.State);
            AssertContains("allowed-networks", delivery.Error ?? "");
            AssertEqual(0, rig.Listener.Requests.Count, "nothing reached the listener");
        }

        private static Task PreferencesAsync(Rig rig)
        {
            DateTime noon = new DateTime(2026, 10, 7, 12, 0, 0, DateTimeKind.Utc);
            DateTime night = new DateTime(2026, 10, 7, 23, 30, 0, DateTimeKind.Utc);
            DeliveryPreferences none = new DeliveryPreferences();
            AssertTrue(DeliveryPreferenceService.Decide(none, PushNotificationKinds.Proposal, noon).Push, "a decision pushes by default");
            DeliveryDecision alert = DeliveryPreferenceService.Decide(none, PushNotificationKinds.ModelAlert, noon);
            AssertEqual(DeliveryModeEnum.HeldForBrief, alert.Mode, "a notice waits for the brief");
            AssertFalse(alert.Push);
            AssertTrue(DeliveryPreferenceService.Decide(none, "something.else", noon).Push, "not a Needs You kind");
            DeliveryPreferences chosen = new DeliveryPreferences
            {
                Tiers = new List<DeliveryTierPreference> { new DeliveryTierPreference { Tier = InboxTierEnum.Decision, Mode = DeliveryModeEnum.InAppOnly } },
                Kinds = new List<DeliveryKindPreference> { new DeliveryKindPreference { Kind = PushNotificationKinds.CliPermission, Mode = DeliveryModeEnum.PushNow } },
                QuietHours = new QuietHours { TimeZone = "UTC", Start = "22:00", End = "07:00" }
            };
            AssertFalse(DeliveryPreferenceService.Decide(chosen, PushNotificationKinds.Proposal, noon).Push, "the tier's choice");
            AssertTrue(DeliveryPreferenceService.Decide(chosen, PushNotificationKinds.CliPermission, noon).Push, "the kind's choice wins");
            AssertFalse(DeliveryPreferenceService.Decide(chosen, PushNotificationKinds.CliPermission, night).Push, "quiet hours hold it");
            chosen.QuietHours.FirstTierBreaks = true;
            AssertTrue(DeliveryPreferenceService.Decide(chosen, PushNotificationKinds.CliPermission, night).Push, "the first tier may break them");
            AssertFalse(DeliveryPreferenceService.Decide(chosen, PushNotificationKinds.Failed, night).Push, "another tier may not");
            AssertTrue(DeliveryPreferenceService.InQuietHours(new QuietHours { TimeZone = "UTC", Start = "22:00", End = "07:00" }, new DateTime(2026, 10, 8, 6, 59, 0, DateTimeKind.Utc)), "across midnight");
            AssertFalse(DeliveryPreferenceService.InQuietHours(new QuietHours { TimeZone = "UTC", Start = "22:00", End = "07:00" }, new DateTime(2026, 10, 8, 7, 0, 0, DateTimeKind.Utc)), "the end is outside");
            return Task.CompletedTask;
        }

        private static async Task PreferencesStoredAsync(Rig rig)
        {
            DeliveryPreferenceService preferences = new DeliveryPreferenceService(rig.Db, rig.Clock);
            DeliveryPreferences empty = await preferences.ReadAsync("usr_notify");
            AssertEqual(3, empty.Tiers.Count);
            AssertTrue(empty.Tiers.All(t => t.IsDefault), "every tier has its default");
            AssertEqual(DeliveryModeEnum.HeldForBrief, empty.Tiers.Single(t => t.Tier == InboxTierEnum.Notice).Mode);
            await AssertThrowsAsync<ArgumentException>(() => preferences.ReplaceAsync(Tenant, "usr_notify", new DeliveryPreferences { Kinds = new List<DeliveryKindPreference> { new DeliveryKindPreference { Kind = "not_a_kind" } } }), "an unknown kind");
            await AssertThrowsAsync<ArgumentException>(() => preferences.ReplaceAsync(Tenant, "usr_notify", new DeliveryPreferences { QuietHours = new QuietHours { TimeZone = "Mars/Olympus" } }), "an unknown time zone");
            await AssertThrowsAsync<ArgumentException>(() => preferences.ReplaceAsync(Tenant, "usr_notify", new DeliveryPreferences { QuietHours = new QuietHours { Start = "25:00" } }), "an hour that does not exist");
            DeliveryPreferences stored = await preferences.ReplaceAsync(Tenant, "usr_notify", new DeliveryPreferences
            {
                Tiers = new List<DeliveryTierPreference> { new DeliveryTierPreference { Tier = InboxTierEnum.Notice, Mode = DeliveryModeEnum.PushNow } },
                Kinds = new List<DeliveryKindPreference> { new DeliveryKindPreference { Kind = PushNotificationKinds.Failed, Mode = DeliveryModeEnum.InAppOnly } },
                QuietHours = new QuietHours { TimeZone = "Europe/Berlin", Start = "22:00", End = "07:00", FirstTierBreaks = true }
            });
            AssertFalse(stored.Tiers.Single(t => t.Tier == InboxTierEnum.Notice).IsDefault);
            AssertTrue(stored.Tiers.Single(t => t.Tier == InboxTierEnum.Decision).IsDefault);
            DeliveryPreferences read = await preferences.ReadAsync("usr_notify");
            AssertEqual(DeliveryModeEnum.PushNow, read.Tiers.Single(t => t.Tier == InboxTierEnum.Notice).Mode);
            AssertEqual(DeliveryModeEnum.InAppOnly, read.Kinds.Single().Mode);
            AssertEqual("Europe/Berlin", read.QuietHours!.TimeZone);
            AssertTrue(read.QuietHours.FirstTierBreaks);
            DeliveryDecision decision = await preferences.DecideAsync("usr_notify", PushNotificationKinds.Failed);
            AssertFalse(decision.Push, "the stored kind's choice");
        }

        private static NotificationOccurrence Occurrence(string eventName, string subjectId, string? dedupe = null)
        {
            return new NotificationOccurrence { TenantId = Tenant, EventName = eventName, SubjectType = "test", SubjectId = subjectId, Title = eventName + " " + subjectId, DedupeKey = dedupe };
        }

        private static async Task<NotificationDelivery> OnlyAsync(Rig rig, string subjectId)
        {
            List<NotificationDelivery> all = new List<NotificationDelivery>();
            foreach (NotificationEndpoint endpoint in (await rig.Db.NotificationEndpoints.EnumerateAsync(Tenant, new EnumerationQuery { MaxResults = 50 })).Objects)
                all.AddRange((await rig.Db.NotificationDeliveries.EnumerateAsync(endpoint.Id, new NotificationDeliveryQuery { MaxResults = 50 })).Objects);
            return all.Single(d => d.SubjectId == subjectId);
        }

        private static NotificationEndpointRequest Change(NotificationEndpointRequest request, Action<NotificationEndpointRequest> change)
        {
            change(request);
            return request;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using NotificationListener listener = new NotificationListener();
                Rig rig = new Rig(db.Driver, listener);
                await db.Driver.OutboundAllowedNetworks.ReplaceAsync(Tenant, new List<OutboundAllowedNetwork>
                {
                    new OutboundAllowedNetwork { TenantId = Tenant, Network = "127.0.0.1", AddedByUserId = "usr_notify", Reason = "the test listener" }
                }).ConfigureAwait(false);
                rig.Policy.Invalidate(Tenant);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Rig
        {
            internal DatabaseDriver Db { get; }

            internal NotificationListener Listener { get; }

            internal SettableTimeProvider Clock { get; } = new SettableTimeProvider();

            internal ArmadaSettings Settings { get; } = new ArmadaSettings();

            internal SecretStore Secrets { get; }

            internal OutboundAddressPolicy Policy { get; }

            internal NotificationEndpointService Endpoints { get; }

            internal NotificationDispatcher Dispatcher { get; }

            internal Rig(DatabaseDriver db, NotificationListener listener)
            {
                Db = db;
                Listener = listener;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                Secrets = new SecretStore(db, new SecretProtector(new MasterKeyProvider(null, "notify", Path.Combine(TestTemp.NewDirectory("notify"), "master.key"))));
                Policy = new OutboundAddressPolicy(db, Settings);
                Endpoints = new NotificationEndpointService(db, Secrets, Policy, Clock);
                Dispatcher = new NotificationDispatcher(db, Settings, logging, Clock) { Sender = new NotificationSender(Secrets, Policy, Settings, Clock) };
            }
        }
    }
}
