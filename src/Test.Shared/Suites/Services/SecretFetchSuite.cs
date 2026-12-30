namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes;
    using Armada.Server;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// get_secret: an employee gets the value of a secret it was granted when a person asks in a conversation, and in a mission.
    /// Every rule that keeps a secret away says why, and no answer without a value is recorded as a use.
    /// </summary>
    public sealed class SecretFetchSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecretFetch";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Secrets on demand", new List<TestCaseDescriptor>
            {
                Case("person_gets_the_value", "In a conversation turn that a person started, a granted employee gets the value by name or id; the use is recorded and what is stored shows the mark", TestTags.Positive, PersonAsync),
                Case("no_grant", "Without a grant the answer names the secret and says that an admin grants it in the vault", TestTags.Negative, NoGrantAsync),
                Case("scope", "A grant for one vessel or another duty does not cover a conversation, and says what to change", TestTags.Negative, ScopeAsync),
                Case("ended", "An expired or revoked grant, an expired secret and an employee that is frozen or remote get nothing", TestTags.Negative, EndedAsync),
                Case("not_the_runs_own", "A brokered grant, one for a registry and one of a tool server are not handed out", TestTags.Negative, OthersAsync),
                Case("admiral_value_on_harbor", "A value the Admiral keeps goes to a turn on a Harbor only when the grant names that Harbor and the Harbor watches for it", TestTags.Negative, HarborAsync),
                Case("harbor_value", "A value that a Harbor holds is never returned: the turn there is told its variable, and a turn elsewhere is refused", TestTags.Negative, HeldAsync),
                Case("harbor_turn_start", "A turn on a Harbor starts with the secrets that Harbor holds and with no other, and only when a person started it", TestTags.Positive, HarborStartAsync),
                Case("harbor_watch", "A connected Harbor watches for the value it is told", TestTags.Positive, WatchAsync),
                Case("outside_parties", "A turn that chat, a webhook, a trigger or an outside agent started gets nothing, also when a person wrote as well", TestTags.Negative, OutsideAsync),
                Case("nobody_asked", "A wake, a report, a summary, a consult and a sender that is no active person get nothing", TestTags.Negative, NobodyAsync),
                Case("permission_answer", "A turn that goes on after a person answered a permission prompt is still the person's request; any other follow-up is not", TestTags.Positive, AnsweredAsync),
                Case("mission", "A mission fetches what its vessel is granted; another vessel and a shadow run do not", TestTags.Positive, MissionAsync),
                Case("callers", "A person, an unknown turn and the turn of another employee get nothing", TestTags.Negative, CallersAsync),
                Case("watched_again", "A later turn of the conversation watches again for what an earlier one fetched", TestTags.Positive, WatchedAgainAsync),
                Case("guidance", "Every conversation prompt names get_secret once, and the tool runs without approval for runs only", TestTags.Positive, GuidanceAsync)
            });
        }

        private static async Task PersonAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            SecretGrant grant = await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            AssertContains(value, DeliveredSecrets.Redact("the value " + value), "nobody watches for it yet");

            foreach (string name in new[] { "deploy", grant.SecretId })
            {
                AuthorityResult<FetchedSecret> answer = await fx.AskAsync(turn, name).ConfigureAwait(false);
                AssertEqual(EmployeeWriteStatusEnum.Ok, answer.Status, answer.Message);
                AssertEqual(value, answer.Value!.Value, "the value by " + name);
                AssertEqual("deploy", answer.Value.Name);
                AssertFalse(answer.Value.ToString().Contains(value, StringComparison.Ordinal), "a log line shows the name");
            }

            List<SecretUse> uses = await fx.UsesAsync().ConfigureAwait(false);
            AssertEqual(2, uses.Count, "each fetch is a use");
            SecretUse use = uses[0];
            AssertEqual(SecretRunKindEnum.Turn, use.RunKind);
            AssertEqual(fx.Thread.Id, use.RunId, "the conversation");
            AssertEqual(fx.Employee.Id, use.EmployeeId, "the employee");
            AssertEqual(grant.Id, use.GrantId);
            AssertNull(use.HarborId, "the Admiral's host");
            AssertNull(use.VariableName, "fetched, not handed over at the start");
            AssertTrue(use.CreatedUtc > DateTime.UtcNow.AddMinutes(-1) && use.CreatedUtc <= DateTime.UtcNow.AddSeconds(1), "when");
            AssertNotNull((await fx.Vault.Org.Db.SecretGrants.ReadAsync(SecretGrantFixture.Tenant, grant.Id).ConfigureAwait(false))!.LastUsedUtc, "the grant shows its last use");

            ConversationMessage reply = await fx.Vault.Org.Db.ConversationMessages.CreateAsync(new ConversationMessage
            {
                TenantId = turn.TenantId, UserId = turn.UserId, ConversationId = fx.Thread.Id, Role = ConversationMessageRoleEnum.Assistant, ContentText = "It is " + value, ThinkingText = "I saw " + value
            }, false).ConfigureAwait(false);
            ConversationMessage stored = (await fx.Vault.Org.Db.ConversationMessages.EnumerateAsync(turn.TenantId, fx.Thread.Id, null, 50).ConfigureAwait(false)).Messages.Single(m => m.Id == reply.Id);
            AssertEqual("It is [REDACTED]", stored.ContentText);
            AssertEqual("I saw [REDACTED]", stored.ThinkingText);

            await fx.Vault.Delivery.EndRunAsync(fx.Thread.Id).ConfigureAwait(false);
            AssertTrue((await fx.UsesAsync().ConfigureAwait(false)).All(u => u.EndedUtc.HasValue), "the uses end with the turn");
            AssertEqual("late [REDACTED]", DeliveredSecrets.Redact("late " + value), "and are watched for longer");
        }

        private static async Task NoGrantAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.Vault.SecretAsync("payroll").ConfigureAwait(false);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            await fx.RefusedAsync(turn, "payroll", "payroll", "An admin grants it to you in the vault", "every vessel (*)", "deploy").ConfigureAwait(false);
            string existing = (await fx.AskAsync(turn, "payroll").ConfigureAwait(false)).Message;
            string missing = (await fx.AskAsync(turn, "nothing").ConfigureAwait(false)).Message;
            AssertEqual(existing.Replace("payroll", "nothing", StringComparison.Ordinal), missing, "the answer does not tell whether the secret exists");
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.AskAsync(turn, " ").ConfigureAwait(false)).Status, "no name");
        }

        private static async Task ScopeAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.Vault.SecretAsync("one-vessel").ConfigureAwait(false);
            await fx.Vault.GrantAsync("one-vessel", fx.Employee).ConfigureAwait(false);
            await fx.GiveAsync("builds", SecretGrantFixture.Canary(), r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, "Build"))).ConfigureAwait(false);
            string talk = SecretGrantFixture.Canary();
            await fx.GiveAsync("talks", talk, r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, "Converse"))).ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            await fx.RefusedAsync(turn, "one-vessel", "one-vessel", "a conversation has none", "every vessel (*)", "An admin").ConfigureAwait(false);
            AssertEqual("The secret one-vessel is not available here. The grant covers named vessels only, and a conversation has none. An admin can grant the secret for every vessel (*) in the vault.",
                (await fx.AskAsync(turn, "one-vessel").ConfigureAwait(false)).Message, "the advice is given once");
            await fx.RefusedAsync(turn, "builds", "covers the duties Build and not Converse", "An admin").ConfigureAwait(false);
            AssertEqual(talk, (await fx.AskAsync(turn, "talks").ConfigureAwait(false)).Value!.Value, "a grant for conversations");

            // One grant that does not fit does not stand in the way of one that does.
            await fx.Vault.GrantAsync("one-vessel", fx.Employee, SecretFetchFixture.Everywhere).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.AskAsync(turn, "one-vessel").ConfigureAwait(false)).Status);
        }

        private static async Task EndedAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            Secret old = await fx.Vault.SecretAsync("expired-grant").ConfigureAwait(false);
            await fx.Vault.Org.Db.SecretGrants.CreateAsync(new SecretGrant
            {
                TenantId = SecretGrantFixture.Tenant, SecretId = old.Id, EmployeeId = fx.Employee.Id, VariableName = "TEST_KEY", ExpiresUtc = DateTime.UtcNow.AddMinutes(-1), GrantedByUserId = fx.Vault.Org.Grantor.UserId,
                Scopes = new List<SecretGrantScope> { new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any) }
            }).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "expired-grant", "The grant has expired", "An admin can grant the secret again").ConfigureAwait(false);

            SecretGrant revoked = await fx.GiveAsync("revoked", SecretGrantFixture.Canary()).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.AskAsync(turn, "revoked").ConfigureAwait(false)).Status, "before");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Vault.Grants.RevokeAsync(fx.Vault.Org.Grantor, revoked.Id).ConfigureAwait(false)).Status);
            await fx.RefusedAsync(turn, "revoked", "You hold no grant of a secret named revoked. An admin grants it to you in the vault, for every vessel (*)").ConfigureAwait(false);

            SecretGrant kept = await fx.GiveAsync("old-secret", SecretGrantFixture.Canary()).ConfigureAwait(false);
            Secret secret = (await fx.Vault.Vault.ReadAsync(SecretGrantFixture.Tenant, kept.SecretId).ConfigureAwait(false))!;
            secret.ExpiresUtc = DateTime.UtcNow.AddMinutes(-1);
            await fx.Vault.Org.Db.VaultSecrets.UpdateAsync(secret, null).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "old-secret", "The secret expired at", "renew").ConfigureAwait(false);

            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            fx.Employee.Status = EmployeeStatusEnum.Frozen;
            await fx.Vault.Org.Db.Employees.UpdateAsync(fx.Employee).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "deploy", "is frozen", "An admin can make the employee active again").ConfigureAwait(false);
            fx.Employee.Status = EmployeeStatusEnum.Active;
            fx.Employee.RuntimeKind = EmployeeRuntimeKindEnum.Remote;
            await fx.Vault.Org.Db.Employees.UpdateAsync(fx.Employee).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "deploy", "A remote employee never receives a secret", "Give this work to an employee that runs in Armada").ConfigureAwait(false);
        }

        private static async Task OthersAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            await fx.GiveAsync("brokered", SecretGrantFixture.Canary(), r => { r.DeliveryMode = SecretDeliveryModeEnum.Brokered; r.VariableName = null; }).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "brokered", "The value stays with Armada", "An admin can grant it as a variable or a file").ConfigureAwait(false);

            Secret key = await fx.Vault.SecretAsync("registry", SecretKindEnum.RegistryKey).ConfigureAwait(false);
            await fx.Vault.Org.Db.SecretGrants.CreateAsync(new SecretGrant
            {
                TenantId = SecretGrantFixture.Tenant, SecretId = key.Id, EmployeeId = fx.Employee.Id, VariableName = "TEST_KEY", GrantedByUserId = fx.Vault.Org.Grantor.UserId,
                Scopes = new List<SecretGrantScope> { new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any), new SecretGrantScope(SecretGrantScopeKindEnum.Registry, "reg_test") }
            }).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "registry", "publishing to a registry").ConfigureAwait(false);

            Secret served = await fx.Vault.SecretAsync("served").ConfigureAwait(false);
            await fx.Vault.Org.Db.SecretGrants.CreateAsync(new SecretGrant
            {
                TenantId = SecretGrantFixture.Tenant, SecretId = served.Id, EmployeeId = fx.Employee.Id, GranteeKind = SecretGranteeKindEnum.ToolServer, ToolServerId = "tls_test", GrantedByUserId = fx.Vault.Org.Grantor.UserId,
                Scopes = new List<SecretGrantScope> { new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any) }
            }).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "served", "The grant is for a tool server").ConfigureAwait(false);
        }

        private static async Task HarborAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Harbor near = await HarborAsync(fx, "near").ConfigureAwait(false);
            Harbor far = await HarborAsync(fx, "far").ConfigureAwait(false);
            StubHarborSecretWatch watch = new StubHarborSecretWatch();
            fx.Vault.Delivery.HarborWatch = watch;
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("kept", SecretGrantFixture.Canary()).ConfigureAwait(false);
            await fx.GiveAsync("named", value, r => r.HarborId = near.Id).ConfigureAwait(false);
            Turn here = await fx.TurnAsync(harborId: near.Id).ConfigureAwait(false);
            Turn there = await fx.TurnAsync(harborId: far.Id).ConfigureAwait(false);
            await fx.RefusedAsync(here, "kept", "does not let it be sent to Harbor " + near.Id, "name this Harbor in the grant").ConfigureAwait(false);
            await fx.RefusedAsync(there, "named", "does not let it be sent to Harbor " + far.Id).ConfigureAwait(false);
            AssertEqual(0, watch.Told.Count, "no Harbor heard of a value it may not have");

            watch.Refusal = "It is too old.";
            await fx.RefusedAsync(here, "named", "It is too old.").ConfigureAwait(false);
            watch.Refusal = null;
            AssertEqual(value, (await fx.AskAsync(here, "named").ConfigureAwait(false)).Value!.Value);
            AssertEqual(near.Id, watch.Told.Last().Key);
            AssertEqual(value, watch.Told.Last().Value.Value, "the Harbor watches for it first");
            AssertEqual(near.Id, (await fx.UsesAsync().ConfigureAwait(false)).Single().HarborId, "the use names the host");
            fx.Vault.Delivery.HarborWatch = null;
            await fx.RefusedAsync(here, "named", "cannot be told which value").ConfigureAwait(false);
        }

        private static async Task HeldAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Harbor near = await HarborAsync(fx, "near").ConfigureAwait(false);
            Harbor far = await HarborAsync(fx, "far").ConfigureAwait(false);
            SecretGrant grant = await HoldOnAsync(fx, near, "held").ConfigureAwait(false);
            await fx.RefusedAsync(await fx.TurnAsync().ConfigureAwait(false), "held", "lives on Harbor " + near.Id).ConfigureAwait(false);
            await fx.RefusedAsync(await fx.TurnAsync(harborId: far.Id).ConfigureAwait(false), "held", "lives on Harbor " + near.Id, "right host").ConfigureAwait(false);

            Turn turn = await fx.TurnAsync(harborId: near.Id).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "held", "this run did not receive it", "Ask the person to write again").ConfigureAwait(false);
            await fx.Vault.Org.Db.SecretUses.CreateAsync(new SecretUse
            {
                TenantId = SecretGrantFixture.Tenant, GrantId = grant.Id, SecretId = grant.SecretId, SecretName = "held", RunKind = SecretRunKindEnum.Turn, RunId = fx.Thread.Id, HarborId = near.Id, VariableName = "TEST_KEY", EmployeeId = fx.Employee.Id
            }).ConfigureAwait(false);
            FetchedSecret answer = (await fx.AskAsync(turn, "held").ConfigureAwait(false)).Value!;
            AssertNull(answer.Value, "the Admiral has no value to give");
            AssertEqual("TEST_KEY", answer.VariableName);
            AssertContains("TEST_KEY", answer.Message);
            AssertEqual(1, (await fx.UsesAsync().ConfigureAwait(false)).Count, "the delivery at the start is the use");
        }

        private static async Task HarborStartAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Harbor near = await HarborAsync(fx, "near").ConfigureAwait(false);
            await fx.GiveAsync("kept", SecretGrantFixture.Canary(), r => r.HarborId = near.Id).ConfigureAwait(false);
            SecretGrant held = await HoldOnAsync(fx, near, "held").ConfigureAwait(false);
            HarborConnectionManager manager = new HarborConnectionManager(new HarborService(fx.Vault.Org.Db, LocalLogging.Create()), LocalLogging.Create(), null);
            using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, near.Id, near.TenantId, near.UserId, new AgentRuntimeFactory(LocalLogging.Create()), new[] { "git" }, LocalLogging.Create()).ConfigureAwait(false);
            TurnSecretDelivery secrets = new TurnSecretDelivery(fx.Vault.Org.Db, fx.Vault.Planner, fx.Vault.Delivery, fx.Hosts, LocalLogging.Create(), manager);

            foreach (TurnKindEnum kind in new[] { TurnKindEnum.Message, TurnKindEnum.Report })
            {
                Turn turn = await fx.TurnAsync(kind, place: false).ConfigureAwait(false);
                RemoteAgentRuntime runtime = new RemoteAgentRuntime(manager, near.Id, AgentRuntimeEnum.ClaudeCode);
                IAsyncDisposable? launch = await secrets.PrepareAsync(new RunToken { TurnId = turn.Id, EmployeeId = fx.Employee.Id }, runtime).ConfigureAwait(false);
                AssertNotNull(launch);
                AssertTrue(fx.Hosts.TryRead(turn.Id, out string? placed) && placed == near.Id, "its host is known");
                if (kind == TurnKindEnum.Message)
                {
                    HarborSecret sent = runtime.Secrets!.Single();
                    AssertEqual(held.Id, sent.GrantId, "only what the Harbor holds");
                    AssertNull(sent.Value, "by name");
                }
                else
                {
                    AssertEqual(0, runtime.Secrets?.Count ?? 0, "no person asked");
                }

                await launch!.DisposeAsync().ConfigureAwait(false);
                AssertFalse(fx.Hosts.TryRead(turn.Id, out string? _), "forgotten at the end");
            }

            Turn local = await fx.TurnAsync(place: false).ConfigureAwait(false);
            TestAgentRuntime here = new TestAgentRuntime(LocalLogging.Create());
            await using IAsyncDisposable? prepared = await secrets.PrepareAsync(new RunToken { TurnId = local.Id, EmployeeId = fx.Employee.Id }, here).ConfigureAwait(false);
            AssertNull(here.SecretMaterial, "a turn on the Admiral's host starts with nothing");
            AssertNull(await secrets.PrepareAsync(null, here).ConfigureAwait(false), "a chat with one captain has no employee");
        }

        private static async Task WatchAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Harbor near = await HarborAsync(fx, "near").ConfigureAwait(false);
            HarborConnectionManager manager = new HarborConnectionManager(new HarborService(fx.Vault.Org.Db, LocalLogging.Create()), LocalLogging.Create(), null);
            HarborSecretWatch watch = new HarborSecretWatch(manager);
            string value = SecretGrantFixture.Canary();
            HarborSecret secret = new HarborSecret { GrantId = "sgr_watch", TenantId = SecretGrantFixture.Tenant, RunId = "fetch-watch", Name = "watched", VariableName = "ARMADA_FETCHED_SECRET", Value = value };
            AssertContains("cannot be given secrets", await watch.WatchAsync(near.Id, secret).ConfigureAwait(false) ?? "", "a Harbor that is not connected");
            using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, near.Id, near.TenantId, near.UserId, new AgentRuntimeFactory(LocalLogging.Create()), new[] { "git" }, LocalLogging.Create()).ConfigureAwait(false);
            AssertContains(value, DeliveredSecrets.Redact("x " + value), "not yet");
            AssertNull(await watch.WatchAsync(near.Id, secret).ConfigureAwait(false), "it confirms");
            AssertEqual("x [REDACTED]", DeliveredSecrets.Redact("x " + value), "the process of the Harbor watches");
        }

        private static async Task OutsideAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);

            Turn chat = await fx.TurnAsync().ConfigureAwait(false);
            string messageId = (await fx.Vault.Org.Db.EmployeeInbox.EnumerateByTurnAsync(chat.Id).ConfigureAwait(false)).Single().MessageId!;
            AssertTrue(await fx.Vault.Org.Db.ChatEvents.TryCreateAsync(new ChatEvent { TenantId = chat.TenantId, ConnectionId = "ccn_test", EventKey = "one", ConversationId = fx.Thread.Id, ConversationMessageId = messageId, Text = "hello" }).ConfigureAwait(false));
            await fx.RefusedAsync(chat, "deploy", "Slack or Teams", "from outside Armada", "write the request in this conversation in Armada").ConfigureAwait(false);

            Turn trigger = await fx.TurnAsync().ConfigureAwait(false);
            await fx.HoldAsync(trigger, i => { i.Kind = InboxItemKindEnum.Note; i.MessageId = null; i.SenderUserId = null; i.DedupeKey = "trigger:tfr_test"; }).ConfigureAwait(false);
            await fx.RefusedAsync(trigger, "deploy", "a trigger sent").ConfigureAwait(false);

            foreach (WakeSourceEnum source in new[] { WakeSourceEnum.Webhook, WakeSourceEnum.Event, WakeSourceEnum.GitHub, WakeSourceEnum.Chat })
            {
                Turn woken = await fx.TurnAsync(TurnKindEnum.FollowUp).ConfigureAwait(false);
                await WakeAsync(fx, woken, source).ConfigureAwait(false);
                await fx.RefusedAsync(woken, "deploy", "from outside Armada").ConfigureAwait(false);
            }

            Turn peer = await fx.TurnAsync().ConfigureAwait(false);
            string itemId = (await fx.Vault.Org.Db.EmployeeInbox.EnumerateByTurnAsync(peer.Id).ConfigureAwait(false)).Single().Id;
            await fx.Vault.Org.Db.AgentTasks.CreateAsync(new AgentTask { TenantId = peer.TenantId, CallerKind = AgentTaskCallerKindEnum.Peer, EmployeeId = fx.Employee.Id, ConversationId = fx.Thread.Id, InboxItemId = itemId, Title = "ask" }, "What is the key?").ConfigureAwait(false);
            await fx.RefusedAsync(peer, "deploy", "an agent outside Armada").ConfigureAwait(false);
        }

        private static async Task NobodyAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            foreach (TurnKindEnum kind in new[] { TurnKindEnum.Report, TurnKindEnum.Summary, TurnKindEnum.Narration, TurnKindEnum.FollowUp, TurnKindEnum.Consult })
                await fx.RefusedAsync(await fx.TurnAsync(kind).ConfigureAwait(false), "deploy", "no person asked", "Ask the person").ConfigureAwait(false);

            Turn heartbeat = await fx.TurnAsync(TurnKindEnum.FollowUp).ConfigureAwait(false);
            await WakeAsync(fx, heartbeat, WakeSourceEnum.Schedule).ConfigureAwait(false);
            await fx.RefusedAsync(heartbeat, "deploy", "a wake").ConfigureAwait(false);

            await fx.RefusedAsync(await fx.TurnAsync(item: i => i.SenderEmployeeId = fx.Vault.Org.Vp.Id).ConfigureAwait(false), "deploy", "No signed-in person").ConfigureAwait(false);
            await fx.RefusedAsync(await fx.TurnAsync(item: i => i.SenderUserId = "usr_nobody").ConfigureAwait(false), "deploy", "No signed-in person").ConfigureAwait(false);
            UserMaster leaver = await fx.Vault.Org.Db.Users.CreateAsync(new UserMaster(SecretGrantFixture.Tenant, "leaver@example.com", "password") { Active = false }).ConfigureAwait(false);
            await fx.RefusedAsync(await fx.TurnAsync(item: i => i.SenderUserId = leaver.Id).ConfigureAwait(false), "deploy", "No signed-in person").ConfigureAwait(false);
        }

        private static async Task AnsweredAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("deploy", value).ConfigureAwait(false);

            // A person's message, a prompt, the person's answer, a second prompt and its answer.
            await fx.TurnAsync().ConfigureAwait(false);
            Turn second = await AnswerAsync(fx, CliPermissionDecisionSourceEnum.Approver).ConfigureAwait(false);
            AssertEqual(value, (await fx.AskAsync(second, "deploy").ConfigureAwait(false)).Value?.Value, "the work goes on");
            Turn third = await AnswerAsync(fx, CliPermissionDecisionSourceEnum.Approver).ConfigureAwait(false);
            AssertEqual(value, (await fx.AskAsync(third, "deploy").ConfigureAwait(false)).Value?.Value, "and on");
            await fx.RefusedAsync(await AnswerAsync(fx, CliPermissionDecisionSourceEnum.AllowRule).ConfigureAwait(false), "deploy", "no person asked").ConfigureAwait(false);

            // The prompt came from a turn that nobody asked for: the answer allows a command and starts no request.
            await fx.TurnAsync(TurnKindEnum.Report).ConfigureAwait(false);
            await fx.RefusedAsync(await AnswerAsync(fx, CliPermissionDecisionSourceEnum.Approver).ConfigureAwait(false), "deploy", "no person asked").ConfigureAwait(false);
        }

        private static async Task MissionAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.Vault.SecretAsync("deploy", SecretKindEnum.Token, value).ConfigureAwait(false);
            await fx.Vault.GrantAsync("deploy", fx.Employee).ConfigureAwait(false);
            Mission mission = await MissionAsync(fx, fx.Vault.Org.Vessel1.Id, null).ConfigureAwait(false);
            AuthorityResult<FetchedSecret> answer = await fx.Fetch.GetAsync(MissionCaller(fx, mission), "deploy").ConfigureAwait(false);
            AssertEqual(value, answer.Value?.Value, answer.Message);
            SecretUse use = (await fx.UsesAsync().ConfigureAwait(false)).Single();
            AssertEqual("Mission " + mission.Id + " " + mission.Id + " " + fx.Vault.Org.Vessel1.Id, use.RunKind + " " + use.RunId + " " + use.MissionId + " " + use.VesselId);

            Mission elsewhere = await MissionAsync(fx, fx.Vault.Org.Vessel2.Id, null).ConfigureAwait(false);
            answer = await fx.Fetch.GetAsync(MissionCaller(fx, elsewhere), "deploy").ConfigureAwait(false);
            AssertContains("The grant does not cover this vessel. An admin can grant it for this vessel in the vault.", answer.Message);
            Mission remote = await MissionAsync(fx, fx.Vault.Org.Vessel1.Id, "hbr_elsewhere").ConfigureAwait(false);
            answer = await fx.Fetch.GetAsync(MissionCaller(fx, remote), "deploy").ConfigureAwait(false);
            AssertContains("does not let it be sent to Harbor hbr_elsewhere", answer.Message, "the Harbor the mission was given to");

            SecretRun shadow = fx.Vault.Run(fx.Employee, r => { r.Shadow = true; r.OnDemand = true; });
            string grantSecret = (await fx.Vault.Org.Db.VaultSecrets.ReadByNameAsync(SecretGrantFixture.Tenant, "deploy").ConfigureAwait(false))!.Id;
            AssertEqual(SecretWithheldEnum.ShadowRun, (await fx.Vault.Planner.PlanSecretAsync(shadow, grantSecret).ConfigureAwait(false)).Withheld.Single().Reason);
            AssertTrue(Armada.Server.Mcp.Tools.McpRunScope.ReadTools.Contains("get_secret"), "a mission may call the tool");
        }

        private static async Task CallersAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            AssertContains("reveals a secret in the vault", (await fx.Fetch.GetAsync(fx.Vault.Org.Admin, "deploy").ConfigureAwait(false)).Message, "a person");
            await fx.RefusedAsync(await fx.TurnAsync(place: false).ConfigureAwait(false), "deploy", "on which host").ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            AuthContext other = fx.CallerOf(turn);
            other.EmployeeId = fx.Vault.Org.Other.Id;
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Fetch.GetAsync(other, "deploy").ConfigureAwait(false)).Status, "a turn of another employee");
            AuthContext tenant = fx.CallerOf(turn);
            tenant.TenantId = EmployeeFixture.TenantB;
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Fetch.GetAsync(tenant, "deploy").ConfigureAwait(false)).Status, "another tenant");
        }

        private static async Task WatchedAgainAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            SecretGrant grant = await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            await fx.Vault.Org.Db.SecretUses.CreateAsync(new SecretUse
            {
                TenantId = SecretGrantFixture.Tenant, GrantId = grant.Id, SecretId = grant.SecretId, SecretName = "deploy", RunKind = SecretRunKindEnum.Turn, RunId = fx.Thread.Id, EmployeeId = fx.Employee.Id,
                CreatedUtc = DateTime.UtcNow.AddDays(-30), EndedUtc = DateTime.UtcNow.AddDays(-30)
            }).ConfigureAwait(false);
            AssertContains(value, DeliveredSecrets.Redact("x " + value), "long forgotten");
            TurnSecretDelivery secrets = new TurnSecretDelivery(fx.Vault.Org.Db, fx.Vault.Planner, fx.Vault.Delivery, fx.Hosts, LocalLogging.Create());
            Turn turn = await fx.TurnAsync(place: false).ConfigureAwait(false);
            await using IAsyncDisposable? launch = await secrets.PrepareAsync(new RunToken { TurnId = turn.Id, EmployeeId = fx.Employee.Id }, new TestAgentRuntime(LocalLogging.Create())).ConfigureAwait(false);
            AssertEqual("x [REDACTED]", DeliveredSecrets.Redact("x " + value));
        }

        private static Task GuidanceAsync()
        {
            AssertContains("call get_secret", ExecutiveTurnBuilder.ConversationInstructions, "every conversation turn is told");
            AssertContains(ToolOffers.CallReadTool, ExecutiveTurnBuilder.ConversationInstructions, "and how to reach it when it is not in the list");
            AssertTrue(AskToolPolicy.IsReadOnly("get_secret"), "it runs at once");
            AssertEqual(ToolAudienceEnum.RunsOnly, McpToolAuthorizationRegistry.GetOrDefault("get_secret").Audience, "for an employee at work only");
            return Task.CompletedTask;
        }

        private static Task<Harbor> HarborAsync(SecretFetchFixture fx, string name)
        {
            return fx.Vault.Org.Db.Harbors.CreateAsync(new Harbor { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, Name = name });
        }

        private static async Task<SecretGrant> HoldOnAsync(SecretFetchFixture fx, Harbor harbor, string name)
        {
            await fx.Vault.Vault.CreateAsync(new Secret { TenantId = SecretGrantFixture.Tenant, Name = name, Kind = SecretKindEnum.Token, HarborId = harbor.Id }, null, fx.Vault.Org.Admin.UserId).ConfigureAwait(false);
            return await fx.Vault.GrantAsync(name, fx.Employee, SecretFetchFixture.Everywhere).ConfigureAwait(false);
        }

        private static async Task WakeAsync(SecretFetchFixture fx, Turn turn, WakeSourceEnum source)
        {
            EmployeeInboxItem item = await fx.HoldAsync(turn, i => { i.Kind = InboxItemKindEnum.Note; i.MessageId = null; i.SenderUserId = null; i.Body = "Wake up."; }).ConfigureAwait(false);
            StandingOrder order = new StandingOrder { TenantId = turn.TenantId, EmployeeId = fx.Employee.Id };
            order.Definition.Title = "order " + item.Id;
            order.Definition.Objective = "Look around.";
            StandingOrderRevision first = new StandingOrderRevision { StandingOrderId = order.Id, Number = 1, TenantId = turn.TenantId, UserId = turn.UserId, Definition = order.Definition };
            await fx.Vault.Org.Db.StandingOrders.CreateAsync(order, first).ConfigureAwait(false);
            AssertTrue(await fx.Vault.Org.Db.Wakes.TryClaimAsync(new Wake { TenantId = turn.TenantId, StandingOrderId = order.Id, EmployeeId = fx.Employee.Id, Source = source, InboxItemId = item.Id, ConversationId = fx.Thread.Id }).ConfigureAwait(false), "the wake was stored");
        }

        // A permission prompt of the turn that started last, its answer, and the turn that the answer starts.
        private static async Task<Turn> AnswerAsync(SecretFetchFixture fx, CliPermissionDecisionSourceEnum source)
        {
            await Task.Delay(20).ConfigureAwait(false);
            CliPermissionRequest request = await fx.Vault.Org.Db.CliPermissionRequests.CreateAsync(new CliPermissionRequest { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, ConversationId = fx.Thread.Id, ToolName = "Bash", InputText = "{}", SummaryText = "ls" }).ConfigureAwait(false);
            AssertTrue(await fx.Vault.Org.Db.CliPermissionRequests.TryDecideAsync(request.Id, CliPermissionRequestStatusEnum.Allowed, source, null, fx.Vault.Org.Admin.UserId, null).ConfigureAwait(false), "decided");
            await Task.Delay(20).ConfigureAwait(false);
            return await fx.TurnAsync(TurnKindEnum.FollowUp, i => { i.Kind = InboxItemKindEnum.Note; i.MessageId = null; i.SenderUserId = null; i.DedupeKey = CliPermissionService.AnswerNoteKey + request.Id; }).ConfigureAwait(false);
        }

        private static Task<Mission> MissionAsync(SecretFetchFixture fx, string vesselId, string? harborId)
        {
            return fx.Vault.Org.Db.Missions.CreateAsync(new Mission("fetch") { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, EmployeeId = fx.Employee.Id, Duty = DutyEnum.Build, VesselId = vesselId, AssignedHarborId = harborId });
        }

        private static AuthContext MissionCaller(SecretFetchFixture fx, Mission mission)
        {
            AuthContext caller = fx.Vault.Org.RunOf(fx.Employee);
            caller.MissionId = mission.Id;
            return caller;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token => await body().ConfigureAwait(false), tags: new List<string> { tag });
        }
    }
}
