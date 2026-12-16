namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Hosted platform services (1.8.0) without a server: the tenant admission gate, the per-tenant request window, and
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
