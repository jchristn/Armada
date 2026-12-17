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
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Hosted platform services (2.0.0) without a server: the tenant admission gate, the per-tenant request window, and
    /// the housekeeping sweeper that purges tenants whose deletion time has passed.
    /// </summary>
    public sealed class HostedTenancyServicesSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HostedTenancy";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("admission_holds_suspended_tenant", "A mission of a suspended tenant waits as TenantSuspended; an active tenant's does not", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata tenant = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Held Co")).ConfigureAwait(false);
                    TenantAdmission admission = new TenantAdmission(testDb.Driver);
                    Mission mission = new Mission("work") { TenantId = tenant.Id };
                    AssertNull(await admission.EvaluateAsync(mission, new List<Captain>(), CancellationToken.None).ConfigureAwait(false), "active tenant admitted");

                    tenant.State = TenantStateEnum.Suspended;
                    await testDb.Driver.Tenants.UpdateAsync(tenant).ConfigureAwait(false);
                    TenantAdmission fresh = new TenantAdmission(testDb.Driver);
                    MissionAssignmentBlocker? blocker = await fresh.EvaluateAsync(mission, new List<Captain>(), CancellationToken.None).ConfigureAwait(false);
                    AssertNotNull(blocker, "suspended tenant held");
                    AssertEqual(MissionAssignmentBlockerReasonEnum.TenantSuspended, blocker.Reason);

                    Mission noTenant = new Mission("local");
                    AssertNull(await fresh.EvaluateAsync(noTenant, new List<Captain>(), CancellationToken.None).ConfigureAwait(false), "a mission with no tenant is never held");
                }
            }));

            cases.Add(CaseAsync("admission_counts_tenant_concurrency", "MaxConcurrentMissions counts only the tenant's own running missions", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata tenant = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Busy Co")).ConfigureAwait(false);
                    await testDb.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = tenant.Id, MaxConcurrentMissions = 2 }).ConfigureAwait(false);
                    Mission mission = new Mission("work") { TenantId = tenant.Id };

                    List<Captain> captains = new List<Captain>
                    {
                        new Captain("mine-1") { TenantId = tenant.Id, ActiveMissionCount = 1 },
                        new Captain("other") { TenantId = "ten_other", ActiveMissionCount = 5 }
                    };
                    AssertNull(await new TenantAdmission(testDb.Driver).EvaluateAsync(mission, captains, CancellationToken.None).ConfigureAwait(false), "1 of 2 running");

                    captains.Add(new Captain("mine-2") { TenantId = tenant.Id, ActiveMissionCount = 1 });
                    MissionAssignmentBlocker? blocker = await new TenantAdmission(testDb.Driver).EvaluateAsync(mission, captains, CancellationToken.None).ConfigureAwait(false);
                    AssertNotNull(blocker, "2 of 2 running");
                    AssertEqual(MissionAssignmentBlockerReasonEnum.TenantConcurrencyLimit, blocker.Reason);
                }
            }));

            cases.Add(Case("rate_window_resets", "The per-tenant request window refuses past the limit, separates tenants, and resets after a minute", TestTags.Negative, () =>
            {
                TenantRateLimitSettings settings = new TenantRateLimitSettings { Enabled = true, RequestsPerMinute = 10 };
                TenantRequestRateLimiter limiter = new TenantRequestRateLimiter(settings);
                DateTime start = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
                for (int i = 0; i < 10; i++) AssertNull(limiter.TryAcquire("ten_a", start.AddSeconds(i)), "request " + i);
                TimeSpan? wait = limiter.TryAcquire("ten_a", start.AddSeconds(20));
                AssertNotNull(wait, "11th refused");
                AssertTrue(wait.Value <= TimeSpan.FromSeconds(40) && wait.Value >= TimeSpan.FromSeconds(1), "retry within the window");
                AssertNull(limiter.TryAcquire("ten_b", start.AddSeconds(20)), "another tenant has its own budget");
                AssertNull(limiter.TryAcquire("ten_a", start.AddSeconds(61)), "window reset");

                settings.Enabled = false;
                for (int i = 0; i < 50; i++) AssertNull(limiter.TryAcquire("ten_a", start.AddSeconds(62)), "disabled");
            }));

            cases.Add(CaseAsync("sweeper_purges_due_tenants_only", "The sweeper purges a PendingDeletion tenant past its time and leaves a future one and active ones", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = Logging();
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.DataDirectory = TestTemp.NewDirectory("hosted-sweeper");
                    TenantExportService exports = new TenantExportService(testDb.Driver, settings, logging);
                    TenantPurgeService purge = new TenantPurgeService(testDb.Driver, settings, logging) { Exports = exports };
                    TenantLifecycleSweeper sweeper = new TenantLifecycleSweeper(testDb.Driver, purge, exports, logging);

                    DateTime now = DateTime.UtcNow;
                    TenantMetadata due = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Due Co")).ConfigureAwait(false);
                    due.State = TenantStateEnum.PendingDeletion;
                    due.DeletionScheduledUtc = now.AddMinutes(-1);
                    await testDb.Driver.Tenants.UpdateAsync(due).ConfigureAwait(false);
                    await testDb.Driver.Fleets.CreateAsync(new Fleet("due-fleet") { TenantId = due.Id }).ConfigureAwait(false);

                    TenantMetadata later = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Later Co")).ConfigureAwait(false);
                    later.State = TenantStateEnum.PendingDeletion;
                    later.DeletionScheduledUtc = now.AddDays(5);
                    await testDb.Driver.Tenants.UpdateAsync(later).ConfigureAwait(false);

                    TenantMetadata active = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Active Co")).ConfigureAwait(false);

                    int purged = await sweeper.TickAsync(now).ConfigureAwait(false);
                    AssertEqual(1, purged, "one tenant purged");
                    AssertNull(await testDb.Driver.Tenants.ReadAsync(due.Id).ConfigureAwait(false), "due tenant gone");
                    AssertEqual(0L, await testDb.Driver.Tenants.CountRowsAsync(due.Id, "fleets").ConfigureAwait(false), "due tenant's fleets gone");
                    AssertNotNull(await testDb.Driver.Tenants.ReadAsync(later.Id).ConfigureAwait(false), "future deletion kept");
                    AssertNotNull(await testDb.Driver.Tenants.ReadAsync(active.Id).ConfigureAwait(false), "active tenant kept");
                    AssertEqual(0, await sweeper.TickAsync(now).ConfigureAwait(false), "second pass purges nothing");
                }
            }));

            cases.Add(Case("retention_effective_days", "A plan retention only shortens the server's; zero or null means no limit", TestTags.Positive, () =>
            {
                AssertEqual(30, TenantRetentionPass.EffectiveDays(30, null));
                AssertEqual(7, TenantRetentionPass.EffectiveDays(30, 7));
                AssertEqual(30, TenantRetentionPass.EffectiveDays(30, 90), "a longer plan does not extend the server");
                AssertEqual(7, TenantRetentionPass.EffectiveDays(0, 7), "a plan limit applies when server expiry is off");
                AssertEqual(0, TenantRetentionPass.EffectiveDays(0, null));
            }));

            cases.Add(CaseAsync("retention_pass_expires_only_short_plan_tenant", "A tenant with a 7-day plan loses its 20-day-old finished mission; another tenant keeps its own", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata shortPlan = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Short Co")).ConfigureAwait(false);
                    TenantMetadata noPlan = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Long Co")).ConfigureAwait(false);
                    await testDb.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = shortPlan.Id, RetentionDays = 7 }).ConfigureAwait(false);
                    DateTime old = DateTime.UtcNow.AddDays(-20);
                    Mission shortMission = await testDb.Driver.Missions.CreateAsync(new Mission("short old") { TenantId = shortPlan.Id, Status = MissionStatusEnum.Complete, CompletedUtc = old }).ConfigureAwait(false);
                    Mission longMission = await testDb.Driver.Missions.CreateAsync(new Mission("long old") { TenantId = noPlan.Id, Status = MissionStatusEnum.Complete, CompletedUtc = old }).ConfigureAwait(false);

                    ArmadaSettings settings = new ArmadaSettings();
                    settings.Database = !TestDatabaseConfig.IsSqlite
                        ? TestDatabaseConfig.BuildSettings(TestDatabaseConfig.BaseDatabaseName + "_shared")
                        : new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = testDb.ConnectionString.Replace("Data Source=", "").Split(';')[0] };
                    settings.DataRetentionDays = 30;
                    int deleted = await new TenantRetentionPass(testDb.Driver, settings, Logging()).RunAsync().ConfigureAwait(false);
                    AssertTrue(deleted >= 1, "rows deleted");
                    AssertNull(await testDb.Driver.Missions.ReadAsync(shortMission.Id).ConfigureAwait(false), "short-plan tenant's old mission expired");
                    AssertNotNull(await testDb.Driver.Missions.ReadAsync(longMission.Id).ConfigureAwait(false), "other tenant's mission kept until the server's 30 days");
                }
            }));

            cases.Add(CaseAsync("harbor_over_limit_is_refused", "A new Harbor past MaxHarbors gets a refused handshake naming the limit; a known one still links", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata tenant = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Harbor Co")).ConfigureAwait(false);
                    await testDb.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = tenant.Id, MaxHarbors = 1 }).ConfigureAwait(false);
                    HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, Logging()), Logging(), null);

                    Armada.Core.Harbor.HarborHandshakeAck first = await manager.OnHandshakeAsync(
                        new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = "hbr_one", Name = "one" }, tenant.Id, null, (message, ct) => Task.CompletedTask).ConfigureAwait(false);
                    AssertTrue(first.Accepted, "first Harbor accepted: " + first.Reason);

                    Armada.Core.Harbor.HarborHandshakeAck second = await manager.OnHandshakeAsync(
                        new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = "hbr_two", Name = "two" }, tenant.Id, null, (message, ct) => Task.CompletedTask).ConfigureAwait(false);
                    AssertFalse(second.Accepted, "second Harbor refused");
                    AssertContains("at most 1", second.Reason ?? "");

                    Armada.Core.Harbor.HarborHandshakeAck again = await manager.OnHandshakeAsync(
                        new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = "hbr_one", Name = "one" }, tenant.Id, null, (message, ct) => Task.CompletedTask).ConfigureAwait(false);
                    AssertTrue(again.Accepted, "an existing Harbor relinks at the limit");
                }
            }));

            cases.Add(CaseAsync("suspending_closes_live_harbor_links", "Suspending a tenant closes its live Harbor links and leaves other tenants' links open", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata suspended = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Closing Co")).ConfigureAwait(false);
                    TenantMetadata other = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Open Co")).ConfigureAwait(false);
                    HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, Logging()), Logging(), null);
                    bool closedSuspended = false;
                    bool closedOther = false;
                    await manager.OnHandshakeAsync(new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = "hbr_closing", Name = "closing" }, suspended.Id, null,
                        (message, ct) => Task.CompletedTask, CancellationToken.None, () => closedSuspended = true).ConfigureAwait(false);
                    await manager.OnHandshakeAsync(new Armada.Core.Harbor.HarborHandshake { ProtocolVersion = Armada.Core.Harbor.HarborProtocol.Version, HarborId = "hbr_open", Name = "open" }, other.Id, null,
                        (message, ct) => Task.CompletedTask, CancellationToken.None, () => closedOther = true).ConfigureAwait(false);

                    ArmadaSettings settings = new ArmadaSettings();
                    settings.DataDirectory = TestTemp.NewDirectory("hosted-links");
                    TenantProvisioningService provisioning = new TenantProvisioningService(testDb.Driver, settings, Logging()) { HarborLinks = manager };
                    await provisioning.SetStateAsync(suspended.Id, new TenantStateRequest { State = TenantStateEnum.Suspended, Reason = "test" }).ConfigureAwait(false);

                    AssertTrue(closedSuspended, "suspended tenant's link closed");
                    AssertFalse(closedOther, "other tenant's link left open");
                    AssertFalse(manager.ConnectedHarborIds.Contains("hbr_closing"), "suspended Harbor no longer connected");
                    AssertTrue(manager.ConnectedHarborIds.Contains("hbr_open"), "other Harbor still connected");
                }
            }));

            cases.Add(CaseAsync("duplicate_email_report", "The duplicate email report names an email used in two tenants and not one used in a single tenant", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata a = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Dup A")).ConfigureAwait(false);
                    TenantMetadata b = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Dup B")).ConfigureAwait(false);
                    await testDb.Driver.Users.CreateAsync(new UserMaster(a.Id, "shared@example.com", "Password-1234")).ConfigureAwait(false);
                    await testDb.Driver.Users.CreateAsync(new UserMaster(b.Id, "Shared@Example.com", "Password-1234")).ConfigureAwait(false);
                    await testDb.Driver.Users.CreateAsync(new UserMaster(a.Id, "only-a@example.com", "Password-1234")).ConfigureAwait(false);
                    List<string> duplicates = await DuplicateEmailReport.FindAsync(testDb.Driver).ConfigureAwait(false);
                    AssertEqual(1, duplicates.Count, "one duplicate: " + String.Join(",", duplicates));
                    AssertTrue(String.Equals("shared@example.com", duplicates[0], StringComparison.OrdinalIgnoreCase));
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Hosted Tenancy Services",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static LoggingModule Logging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return CaseAsync(caseId, displayName, tag, () =>
            {
                body();
                return Task.CompletedTask;
            });
        }

        #endregion
    }
}
