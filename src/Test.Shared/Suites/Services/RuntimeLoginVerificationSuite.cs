namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Verification of runtime logins (ML-3.2, ML-3.3, ML-3.6, ML-3.7, ML-3.13): a SignedOut or Expired login quarantines
    /// its idle bound captains with "runtime login signed out" and a SignedIn one releases only those, a working captain and
    /// a foreign quarantine are untouched, the email mismatch and same-account warnings, an unreachable Harbor, the
    /// scheduled service's interval, notifications and expiry warnings, and the doctor report. Probes are scripted.
    /// </summary>
    public sealed class RuntimeLoginVerificationSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("notification_event_type_follows_status", "N-1: a notified login that is signed out or expired maps to runtime_login.signed_out (which pushes), a signed-in one to runtime_login.expiring", TestTags.Positive, ct =>
            {
                foreach (RuntimeLoginStatusEnum status in new[] { RuntimeLoginStatusEnum.SignedOut, RuntimeLoginStatusEnum.Expired })
                    AssertEqual(RuntimeLoginVerificationService.SignedOutEventType, RuntimeLoginVerificationService.NotificationEventType(new RuntimeLogin { Status = status }), status + " is a sign-out");
                AssertEqual(RuntimeLoginVerificationService.ExpiringEventType, RuntimeLoginVerificationService.NotificationEventType(new RuntimeLogin { Status = RuntimeLoginStatusEnum.SignedIn }), "SignedIn is an expiry warning");
                return Task.CompletedTask;
            }));

            cases.Add(Case("signed_out_quarantines_signed_in_releases", "SignedOut quarantines idle bound captains; SignedIn releases only those; working captains, foreign holds and unbound captains are untouched", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-gate").ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "personal@example.com", Runtime = AgentRuntimeEnum.ClaudeCode }, ct).ConfigureAwait(false);

                Captain idleA = await fixture.NewCaptainAsync(tenant, "gate-a", login.Id, ct).ConfigureAwait(false);
                Captain idleB = await fixture.NewCaptainAsync(tenant, "gate-b", login.Id, ct).ConfigureAwait(false);
                Captain held = await fixture.NewCaptainAsync(tenant, "gate-held", login.Id, ct).ConfigureAwait(false);
                held.State = CaptainStateEnum.Quarantined;
                held.QuarantineReason = "operator hold";
                await db.Captains.UpdateAsync(held, ct).ConfigureAwait(false);
                Captain working = await fixture.NewCaptainAsync(tenant, "gate-working", login.Id, ct).ConfigureAwait(false);
                working.State = CaptainStateEnum.Working;
                working.ActiveMissionCount = 1;
                await db.Captains.UpdateAsync(working, ct).ConfigureAwait(false);
                Captain unbound = await fixture.NewCaptainAsync(tenant, "gate-unbound", null, ct).ConfigureAwait(false);

                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedOut);
                RuntimeLogin signedOut = await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, signedOut.Status);
                await AssertCaptainAsync(db, idleA.Id, CaptainStateEnum.Quarantined, RuntimeLoginCaptainGate.Reason).ConfigureAwait(false);
                await AssertCaptainAsync(db, idleB.Id, CaptainStateEnum.Quarantined, RuntimeLoginCaptainGate.Reason).ConfigureAwait(false);
                await AssertCaptainAsync(db, held.Id, CaptainStateEnum.Quarantined, "operator hold").ConfigureAwait(false);
                await AssertCaptainAsync(db, working.Id, CaptainStateEnum.Working, null).ConfigureAwait(false);
                await AssertCaptainAsync(db, unbound.Id, CaptainStateEnum.Idle, null).ConfigureAwait(false);
                Captain? quarantined = await db.Captains.ReadAsync(idleA.Id, ct).ConfigureAwait(false);
                AssertNull(quarantined!.QuarantineUntilUtc, "held until it verifies again, not for a fixed window");
                AssertEqual(1, fixture.Changed.Count, "the change callback ran once");

                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.Unreachable);
                await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                await AssertCaptainAsync(db, idleA.Id, CaptainStateEnum.Quarantined, RuntimeLoginCaptainGate.Reason).ConfigureAwait(false);

                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedIn, "personal@example.com");
                RuntimeLogin signedIn = await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, signedIn.Status);
                AssertNotNull(signedIn.LastVerifiedUtc, "verified");
                await AssertCaptainAsync(db, idleA.Id, CaptainStateEnum.Idle, null).ConfigureAwait(false);
                await AssertCaptainAsync(db, idleB.Id, CaptainStateEnum.Idle, null).ConfigureAwait(false);
                await AssertCaptainAsync(db, held.Id, CaptainStateEnum.Quarantined, "operator hold").ConfigureAwait(false);

                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.Expired);
                await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                await AssertCaptainAsync(db, idleA.Id, CaptainStateEnum.Quarantined, RuntimeLoginCaptainGate.Reason).ConfigureAwait(false);
            }));

            cases.Add(Case("email_mismatch_warning", "After Verify, an email-shaped name that differs from the probed account adds a warning; a match adds none", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(testDb.Driver);
                string tenant = await fixture.NewTenantAsync("verify-mismatch").ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "personal@example.com", Runtime = AgentRuntimeEnum.ClaudeCode }, ct).ConfigureAwait(false);
                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedIn, "work@example.net");
                RuntimeLogin mismatched = await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, mismatched.Status, "a mismatch warns, it does not block");
                AssertEqual("work@example.net", mismatched.AccountEmail);
                AssertContains("Signed in as work@example.net, but this login is named personal@example.com", mismatched.StatusDetail ?? "");

                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedIn, "Personal@Example.com");
                RuntimeLogin matched = await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertFalse((matched.StatusDetail ?? "").Contains("but this login is named", StringComparison.Ordinal), "the warning clears");
            }));

            cases.Add(Case("duplicate_accounts_flag_both", "Two logins on one host signed in to the same account are both flagged; another runtime or host is not", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-dup").ConfigureAwait(false);
                Harbor harbor = await db.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Laptop" }, ct).ConfigureAwait(false);
                RuntimeLogin first = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "First", Runtime = AgentRuntimeEnum.Codex }, ct).ConfigureAwait(false);
                RuntimeLogin second = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Second", Runtime = AgentRuntimeEnum.Codex }, ct).ConfigureAwait(false);
                RuntimeLogin otherRuntime = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Gemini", Runtime = AgentRuntimeEnum.Gemini }, ct).ConfigureAwait(false);
                RuntimeLogin otherHost = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Remote", Runtime = AgentRuntimeEnum.Codex, HarborId = harbor.Id }, ct).ConfigureAwait(false);
                foreach (RuntimeLogin login in new[] { first, second, otherRuntime })
                    fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedIn, "codex-a@example.com");

                await fixture.Operations.VerifyAsync(tenant, first.Id, ct).ConfigureAwait(false);
                await fixture.Operations.VerifyAsync(tenant, otherRuntime.Id, ct).ConfigureAwait(false);
                RuntimeLogin secondAfter = await fixture.Operations.VerifyAsync(tenant, second.Id, ct).ConfigureAwait(false);
                AssertContains("Same account as First on this host: quotas are shared.", secondAfter.StatusDetail ?? "");
                RuntimeLogin? firstAfter = await fixture.Logins.ReadAsync(tenant, first.Id, ct).ConfigureAwait(false);
                AssertContains("Same account as Second on this host", firstAfter!.StatusDetail ?? "");
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, firstAfter.Status, "flagging keeps the other login's status");
                RuntimeLogin? geminiAfter = await fixture.Logins.ReadAsync(tenant, otherRuntime.Id, ct).ConfigureAwait(false);
                AssertFalse((geminiAfter!.StatusDetail ?? "").Contains("Same account", StringComparison.Ordinal), "another runtime is not a duplicate");
                RuntimeLogin? remoteAfter = await fixture.Logins.ReadAsync(tenant, otherHost.Id, ct).ConfigureAwait(false);
                AssertFalse((remoteAfter!.StatusDetail ?? "").Contains("Same account", StringComparison.Ordinal), "another host is not a duplicate");

                RuntimeLogin again = await fixture.Operations.VerifyAsync(tenant, second.Id, ct).ConfigureAwait(false);
                AssertEqual(1, CountOf(again.StatusDetail ?? "", "Same account as"), "the warning is not repeated");
            }));

            cases.Add(Case("harbor_unreachable", "A login on a Harbor this Admiral cannot reach verifies as Unreachable; other operations throw RuntimeLoginHostUnreachableException", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-harbor").ConfigureAwait(false);
                Harbor harbor = await db.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Laptop" }, ct).ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Remote", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = harbor.Id }, ct).ConfigureAwait(false);
                RuntimeLogin verified = await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.Unreachable, verified.Status);
                AssertContains("not connected", verified.StatusDetail ?? "");
                AssertEqual(0, fixture.Host.Probes, "nothing ran on the Admiral host");
                await AssertThrowsAsync<RuntimeLoginHostUnreachableException>(() => fixture.Operations.GetSignInAsync(tenant, login.Id, ct), "sign-in").ConfigureAwait(false);
                await AssertThrowsAsync<RuntimeLoginHostUnreachableException>(() => fixture.Operations.DiscoverAsync(tenant, harbor.Id, ct), "discover").ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => fixture.Operations.DiscoverAsync(tenant, "hbr_missing", ct), "unknown Harbor").ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => fixture.Operations.VerifyAsync(tenant, "rlg_missing", ct), "unknown login").ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => fixture.Operations.VerifyAsync("ten_other", login.Id, ct), "other tenant").ConfigureAwait(false);
            }));

            cases.Add(Case("scheduled_verification", "The service verifies every active login on its first pass, then only when due; it notifies once on sign-out and warns once a day before expiry", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-schedule").ConfigureAwait(false);
                RuntimeLogin expiring = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Expiring", Runtime = AgentRuntimeEnum.ClaudeCode }, ct).ConfigureAwait(false);
                RuntimeLogin leaving = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Leaving", Runtime = AgentRuntimeEnum.Codex }, ct).ConfigureAwait(false);
                RuntimeLogin inactive = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Inactive", Runtime = AgentRuntimeEnum.Gemini, Active = false }, ct).ConfigureAwait(false);
                fixture.Host.Set(expiring.Id, RuntimeLoginStatusEnum.SignedIn, null, DateTime.UtcNow.AddDays(2));
                fixture.Host.Set(leaving.Id, RuntimeLoginStatusEnum.SignedOut);

                RuntimeLoginSettings settings = new RuntimeLoginSettings { VerifyIntervalMinutes = 60, ExpiryWarningDays = 7 };
                using RuntimeLoginVerificationService service = new RuntimeLoginVerificationService(fixture.Operations, db, settings, RuntimeLoginTestKit.QuietLogging());
                List<string> notifications = new List<string>();
                service.OnNotification = (login, message) => { lock (notifications) notifications.Add(login.Id + ": " + message); return Task.CompletedTask; };

                int first = await service.RunOnceAsync(true, ct).ConfigureAwait(false);
                AssertEqual(2, first, "every active login on the first pass");
                AssertEqual(2, fixture.Host.Probes, "the inactive login is skipped");
                AssertEqual(0, await service.RunOnceAsync(false, ct).ConfigureAwait(false), "nothing is due again within the interval");
                AssertEqual(1, notifications.Count(n => n.StartsWith(leaving.Id, StringComparison.Ordinal) && n.Contains("quarantined", StringComparison.Ordinal)), "sign-out notified");
                AssertEqual(1, notifications.Count(n => n.StartsWith(expiring.Id, StringComparison.Ordinal) && n.Contains("expires on", StringComparison.Ordinal)), "expiry warned");

                await service.RunOnceAsync(true, ct).ConfigureAwait(false);
                AssertEqual(1, notifications.Count(n => n.StartsWith(leaving.Id, StringComparison.Ordinal)), "still signed out: no repeat");
                AssertEqual(1, notifications.Count(n => n.StartsWith(expiring.Id, StringComparison.Ordinal)), "one expiry warning a day");

                EnumerationResult<ArmadaEvent> events = await db.Events.EnumerateAsync(new EnumerationQuery { EventType = RuntimeLoginVerificationService.ExpiringEventType, MaxResults = 100 }, ct).ConfigureAwait(false);
                AssertTrue(events.Objects.Any(e => e.EntityId == expiring.Id), "expiry event recorded");
                EnumerationResult<ArmadaEvent> signedOut = await db.Events.EnumerateAsync(new EnumerationQuery { EventType = RuntimeLoginVerificationService.SignedOutEventType, MaxResults = 100 }, ct).ConfigureAwait(false);
                AssertTrue(signedOut.Objects.Any(e => e.EntityId == leaving.Id), "sign-out event recorded");

                service.CheckIntervalSeconds = 5;
                service.Start();
                await service.StopAsync(ct).ConfigureAwait(false);
            }));

            cases.Add(Case("scheduled_verification_can_be_disabled", "RuntimeLogins.VerificationEnabled=false stops the scheduled pass (nothing is probed) while an explicit pass still verifies; the setting defaults to true", TestTags.Database, async ct =>
            {
                AssertTrue(new RuntimeLoginSettings().VerificationEnabled, "scheduled verification is on by default");
                AssertTrue(new RuntimeLoginSettings().RenewalEnabled, "renewal is on by default");
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-disabled").ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Seeded", Runtime = AgentRuntimeEnum.ClaudeCode }, ct).ConfigureAwait(false);
                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedOut);

                RuntimeLoginSettings settings = new RuntimeLoginSettings { VerificationEnabled = false };
                using RuntimeLoginVerificationService service = new RuntimeLoginVerificationService(fixture.Operations, db, settings, RuntimeLoginTestKit.QuietLogging());
                AssertEqual(-1, await service.RunScheduledPassAsync(true, ct).ConfigureAwait(false), "a disabled schedule runs no pass");
                AssertEqual(0, fixture.Host.Probes, "nothing is probed while the schedule is off");
                service.CheckIntervalSeconds = 5;
                service.Start();
                await Task.Delay(300, ct).ConfigureAwait(false);
                await service.StopAsync(ct).ConfigureAwait(false);
                AssertEqual(0, fixture.Host.Probes, "the background loop probes nothing while the schedule is off");
                RuntimeLogin kept = (await db.RuntimeLogins.ReadAsync(login.Id, ct).ConfigureAwait(false))!;
                AssertEqual(RuntimeLoginStatusEnum.Unverified, kept.Status, "the recorded status is kept");

                settings.VerificationEnabled = true;
                AssertEqual(1, await service.RunScheduledPassAsync(true, ct).ConfigureAwait(false), "turned back on, the pass verifies");
                AssertEqual(1, fixture.Host.Probes);
            }));

            cases.Add(Case("harbor_link_rechecks_unreachable_logins", "A Harbor that links gets its Unreachable and Unverified logins re-checked at once, with the schedule off; its signed-in logins and other Harbors' logins are left alone", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-link").ConfigureAwait(false);
                Harbor linked = await db.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Laptop" }, ct).ConfigureAwait(false);
                Harbor other = await db.Harbors.CreateAsync(new Harbor { TenantId = tenant, Name = "Desk" }, ct).ConfigureAwait(false);
                await db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "unreachable@example.com", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = linked.Id, Status = RuntimeLoginStatusEnum.Unreachable }, ct).ConfigureAwait(false);
                await db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "never@example.com", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = linked.Id, Status = RuntimeLoginStatusEnum.Unverified }, ct).ConfigureAwait(false);
                await db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "fine@example.com", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = linked.Id, Status = RuntimeLoginStatusEnum.SignedIn }, ct).ConfigureAwait(false);
                await db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "elsewhere@example.com", Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = other.Id, Status = RuntimeLoginStatusEnum.Unreachable }, ct).ConfigureAwait(false);

                RuntimeLoginSettings settings = new RuntimeLoginSettings { VerificationEnabled = false };
                using RuntimeLoginVerificationService service = new RuntimeLoginVerificationService(fixture.Operations, db, settings, RuntimeLoginTestKit.QuietLogging());
                AssertEqual(2, await service.VerifyHarborLoginsAsync(linked.Id, ct).ConfigureAwait(false), "the linked Harbor's Unreachable and Unverified logins are re-checked");
                AssertEqual(0, await service.VerifyHarborLoginsAsync("hbr_none", ct).ConfigureAwait(false), "a Harbor with no logins re-checks nothing");
            }));

            cases.Add(Case("verify_now_after_failed_launch", "UT-01: VerifyNowAsync probes one login at once, even with the schedule off, quarantines its idle captains, records the sign-out event and notifies once; inactive and missing logins return null", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-now").ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "foundation@example.org", Runtime = AgentRuntimeEnum.ClaudeCode }, ct).ConfigureAwait(false);
                RuntimeLogin inactive = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Drained", Runtime = AgentRuntimeEnum.ClaudeCode, Active = false }, ct).ConfigureAwait(false);
                Captain sibling = await fixture.NewCaptainAsync(tenant, "now-sibling", login.Id, ct).ConfigureAwait(false);
                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedIn, "foundation@example.org");
                await fixture.Operations.VerifyAsync(tenant, login.Id, ct).ConfigureAwait(false);
                int probesBefore = fixture.Host.Probes;

                RuntimeLoginSettings settings = new RuntimeLoginSettings { VerificationEnabled = false };
                using RuntimeLoginVerificationService service = new RuntimeLoginVerificationService(fixture.Operations, db, settings, RuntimeLoginTestKit.QuietLogging());
                List<string> notifications = new List<string>();
                service.OnNotification = (notified, message) => { lock (notifications) notifications.Add(notified.Id); return Task.CompletedTask; };

                fixture.Host.Set(login.Id, RuntimeLoginStatusEnum.SignedOut);
                RuntimeLogin? after = await service.VerifyNowAsync(login.Id, ct).ConfigureAwait(false);
                AssertNotNull(after, "an active login is probed");
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, after!.Status);
                AssertEqual(probesBefore + 1, fixture.Host.Probes, "one probe, although the schedule is off");
                await AssertCaptainAsync(db, sibling.Id, CaptainStateEnum.Quarantined, RuntimeLoginCaptainGate.Reason).ConfigureAwait(false);
                AssertEqual(1, notifications.Count(n => n == login.Id), "the sign-out is notified");
                EnumerationResult<ArmadaEvent> signedOut = await db.Events.EnumerateAsync(new EnumerationQuery { EventType = RuntimeLoginVerificationService.SignedOutEventType, MaxResults = 100 }, ct).ConfigureAwait(false);
                AssertTrue(signedOut.Objects.Any(e => e.EntityId == login.Id), "sign-out event recorded");

                await service.VerifyNowAsync(login.Id, ct).ConfigureAwait(false);
                AssertEqual(1, notifications.Count(n => n == login.Id), "still signed out: no repeat notification");
                AssertNull(await service.VerifyNowAsync(inactive.Id, ct).ConfigureAwait(false), "an inactive login is not probed");
                AssertNull(await service.VerifyNowAsync("rlg_missing", ct).ConfigureAwait(false), "a missing login is not probed");
                AssertTrue(RuntimeLoginLaunchFailure.ShouldVerify(new Captain("bound") { LoginId = login.Id }, RuntimeFailureKindEnum.Unclassified));
                AssertTrue(RuntimeLoginLaunchFailure.ShouldVerify(new Captain("bound") { LoginId = login.Id }, RuntimeFailureKindEnum.AuthFailure));
                AssertFalse(RuntimeLoginLaunchFailure.ShouldVerify(new Captain("bound") { LoginId = login.Id }, RuntimeFailureKindEnum.TaskFailure), "a task failure says nothing about the sign-in");
                AssertFalse(RuntimeLoginLaunchFailure.ShouldVerify(new Captain("host default"), RuntimeFailureKindEnum.AuthFailure), "a host default captain has no login to check");
            }));

            cases.Add(Case("api_key_auth_failure_reaches_probe", "An API-key login's probe is told when a bound captain was quarantined for a provider auth failure", TestTags.Database, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                RuntimeLoginOperationsFixture fixture = new RuntimeLoginOperationsFixture(db);
                string tenant = await fixture.NewTenantAsync("verify-key").ConfigureAwait(false);
                RuntimeLogin login = await fixture.Logins.CreateAsync(new RuntimeLogin { TenantId = tenant, Name = "Key", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ApiKey, ConfigDirectory = "/tmp/armada-unused" }, ct).ConfigureAwait(false);
                Captain captain = await fixture.NewCaptainAsync(tenant, "key-captain", login.Id, ct).ConfigureAwait(false);
                AssertFalse(await fixture.Operations.LastLaunchAuthFailed(login, ct).ConfigureAwait(false));
                captain.State = CaptainStateEnum.Quarantined;
                captain.QuarantineReason = "provider auth failure";
                await db.Captains.UpdateAsync(captain, ct).ConfigureAwait(false);
                AssertTrue(await fixture.Operations.LastLaunchAuthFailed(login, ct).ConfigureAwait(false));
            }));

            cases.Add(Case("doctor_report", "armada doctor groups logins by host and harness and fails for captains on a signed-out login", TestTags.Positive, ct =>
            {
                DateTime now = new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc);
                RuntimeLogin signedIn = new RuntimeLogin { Id = "rlg_doc1", Name = "personal@example.com", Runtime = AgentRuntimeEnum.ClaudeCode, Status = RuntimeLoginStatusEnum.SignedIn, AccountEmail = "personal@example.com", LoginExpiresUtc = now.AddDays(3) };
                RuntimeLogin signedOut = new RuntimeLogin { Id = "rlg_doc2", Name = "work@example.net", Runtime = AgentRuntimeEnum.ClaudeCode, Status = RuntimeLoginStatusEnum.SignedOut };
                RuntimeLogin remote = new RuntimeLogin { Id = "rlg_doc3", Name = "codex-a@example.com", Runtime = AgentRuntimeEnum.Codex, HarborId = "hbr_doc", Status = RuntimeLoginStatusEnum.Unreachable };
                List<Captain> captains = new List<Captain>
                {
                    new Captain("alpha", AgentRuntimeEnum.ClaudeCode) { LoginId = "rlg_doc1" },
                    new Captain("bravo", AgentRuntimeEnum.ClaudeCode) { LoginId = "rlg_doc2" }
                };
                RuntimeLoginDoctorReport report = RuntimeLoginDoctorReport.Build(new[] { signedIn, signedOut, remote }, captains, 7, now, new Dictionary<string, string> { ["hbr_doc"] = "Laptop" });
                AssertEqual(1, report.Failures, "one login has captains that cannot run");
                AssertTrue(report.Lines.Any(l => l.Level == RuntimeLoginDoctorLevelEnum.Fail && l.Text.Contains("work@example.net", StringComparison.Ordinal)), "the signed-out login fails");
                AssertTrue(report.Lines.Any(l => l.Text.Contains("Captains: bravo", StringComparison.Ordinal)), "bound captains listed");
                AssertTrue(report.Lines.Any(l => l.Level == RuntimeLoginDoctorLevelEnum.Warn && l.Text.Contains("expires within 7", StringComparison.Ordinal)), "expiry warned");
                AssertTrue(report.Lines.Any(l => l.Level == RuntimeLoginDoctorLevelEnum.Warn && l.Text.Contains("Unreachable", StringComparison.Ordinal)), "unreachable host warned");
                AssertTrue(report.Lines.Any(l => l.Depth == 0 && l.Text == "Admiral host, ClaudeCode: 2 login(s)"), "grouped by host and harness");
                AssertTrue(report.Lines.Any(l => l.Depth == 0 && l.Text.StartsWith("Harbor Laptop (hbr_doc), Codex", StringComparison.Ordinal)), "Harbor named");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginVerification",
                displayName: "Runtime Login Verification",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task AssertCaptainAsync(DatabaseDriver db, string captainId, CaptainStateEnum state, string? reason)
        {
            Captain? captain = await db.Captains.ReadAsync(captainId).ConfigureAwait(false);
            AssertNotNull(captain, captainId);
            AssertEqual(state, captain!.State, captain.Name + " state");
            AssertEqual(reason, captain.QuarantineReason, captain.Name + " reason");
        }

        private static int CountOf(string text, string phrase)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(phrase, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += phrase.Length;
            }

            return count;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginVerification",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
