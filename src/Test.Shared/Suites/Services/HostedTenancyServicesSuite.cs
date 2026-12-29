namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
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

            cases.Add(Case("employees_have_their_own_rate_budget", "The calls of employees' runs and the requests of people never use up each other's budget", TestTags.Negative, () =>
            {
                TenantRequestRateLimiter limiter = new TenantRequestRateLimiter(new TenantRateLimitSettings { RequestsPerMinute = 10, EmployeeRequestsPerMinute = 20 });
                DateTime now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
                AuthContext person = AuthContext.Authenticated("ten_a", "usr_a", false, true, "Session");
                AuthContext run = AuthContext.Authenticated("ten_a", "usr_a", false, false, "Run");
                run.RunTokenId = "rtk_a";
                run.MissionId = "msn_a";
                for (int i = 0; i < 20; i++) AssertNull(limiter.TryAcquire(run, now), "run call " + i);
                AssertNotNull(limiter.TryAcquire(run, now), "the 21st run call is refused");
                for (int i = 0; i < 10; i++) AssertNull(limiter.TryAcquire(person, now), "a person's request " + i + " while the employees are over theirs");
                AssertNotNull(limiter.TryAcquire(person, now), "the 11th request of a person is refused");

                AuthContext admin = AuthContext.Authenticated("ten_a", "usr_b", true, true, "Session");
                for (int i = 0; i < 50; i++) AssertNull(limiter.TryAcquire(admin, now), "a global admin is not limited");
                run.IsAdmin = true;
                AssertNotNull(limiter.TryAcquire(run, now), "a global admin's employee is");
                AssertThrows<ArgumentOutOfRangeException>(() => new TenantRateLimitSettings { EmployeeRequestsPerMinute = 9 }, "too low");
            }));

            cases.Add(CaseAsync("employee_limits_skip_built_in_and_retired", "MaxEmployees and MaxExecutives count neither built-in nor retired employees, and null is unlimited", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata tenant = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Staffed Co")).ConfigureAwait(false);
                    EmployeeService employees = new EmployeeService(testDb.Driver, new OrganizationTreeService(testDb.Driver));
                    AuthContext admin = AuthContext.Authenticated(tenant.Id, "usr_a", false, true, "Session");
                    await employees.CreateBuiltInAsync(new Employee("Ask Armada", "employee.worker") { TenantId = tenant.Id, HasOffice = true, Shared = true }).ConfigureAwait(false);
                    AssertEqual(EmployeeWriteStatusEnum.Ok, (await employees.CreateAsync(admin, new Employee("One", "employee.worker")).ConfigureAwait(false)).Status, "no limit stored");
                    await testDb.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = tenant.Id, MaxEmployees = 2, MaxExecutives = 0 }).ConfigureAwait(false);
                    TenantEntitlements stored = (await testDb.Driver.Tenants.ReadEntitlementsAsync(tenant.Id).ConfigureAwait(false))!;
                    AssertTrue(stored.MaxEmployees == 2 && stored.MaxExecutives == 0 && stored.MaxUsers == null, "stored");

                    EmployeeWriteResult two = await employees.CreateAsync(admin, new Employee("Two", "employee.worker")).ConfigureAwait(false);
                    AssertEqual(EmployeeWriteStatusEnum.Ok, two.Status, "the built-in one does not count");
                    await AssertThrowsAsync<TenantLimitExceededException>(() => employees.CreateAsync(admin, new Employee("Three", "employee.worker")), "over MaxEmployees").ConfigureAwait(false);
                    two.Employee!.Status = EmployeeStatusEnum.Retired;
                    await testDb.Driver.Employees.UpdateAsync(two.Employee).ConfigureAwait(false);
                    AssertEqual(1L, await TenantEntitlementGuard.CountAsync(testDb.Driver, tenant.Id, TenantLimitKindEnum.Employees).ConfigureAwait(false), "a retired one frees its place");
                    AssertThrows<TenantLimitExceededException>(() => TenantEntitlementGuard.EnsureCanCreateAsync(testDb.Driver, tenant.Id, TenantLimitKindEnum.Executives).GetAwaiter().GetResult(), "no executive besides the built-in one");
                }
            }));

            cases.Add(CaseAsync("outside_hold_ends_and_is_undone_with_a_failed_write", "A hold ends at its time, and a change that could not be stored leaves none", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata tenant = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Held Co")).ConfigureAwait(false);
                    ArmadaSettings settings = new ArmadaSettings { HostedMode = true };
                    LoggingModule logging = LocalLogging.Create();
                    DateTime now = DateTime.UtcNow;
                    AccountChangeService changes = new AccountChangeService(testDb.Driver, settings, logging, () => now);
                    AuthContext operatorCaller = AuthContext.Authenticated("default", "usr_op", true, true, "Session");
                    UserMaster planted = new UserMaster(tenant.Id, "planted@x.test", "secret-secret") { IsTenantAdmin = true };
                    AuthContext caller = AuthContext.Authenticated(tenant.Id, planted.Id, false, true, "Session");

                    await AssertThrowsAsync<TimeoutException>(() => changes.StoreAsync(operatorCaller, null, planted, () => throw new TimeoutException("database")), "the write fails").ConfigureAwait(false);
                    AssertNull(await changes.CheckAsync(caller).ConfigureAwait(false), "no hold without a change");
                    await changes.StoreAsync(operatorCaller, null, planted, () => testDb.Driver.Users.CreateAsync(planted)).ConfigureAwait(false);
                    AssertEqual(ActRefusal.AccountHeld, (await changes.CheckAsync(caller).ConfigureAwait(false))!.Code, "held");
                    now = now.AddHours(24).AddMinutes(1);
                    AssertNull(await changes.CheckAsync(caller).ConfigureAwait(false), "over after a day");

                    EnumerationResult<AccountNotice> unsent = await testDb.Driver.AccountNotices.EnumerateAsync(tenant.Id, null, true, new EnumerationQuery()).ConfigureAwait(false);
                    AssertEqual(1L, unsent.TotalRecords, "one notice");
                    await testDb.Driver.AccountNotices.MarkSentAsync(unsent.Objects[0].Id, now).ConfigureAwait(false);
                    AssertEqual(0L, (await testDb.Driver.AccountNotices.EnumerateAsync(tenant.Id, planted.Id, true, new EnumerationQuery()).ConfigureAwait(false)).TotalRecords, "sent");
                    AssertEqual(1L, (await testDb.Driver.AccountNotices.EnumerateAsync(null, planted.Id, false, new EnumerationQuery()).ConfigureAwait(false)).TotalRecords, "kept as a record");
                    AssertTrue(settings.Access.HoldHours(true) == 24 && settings.Access.HoldHours(false) == 0, "defaults");
                    settings.Access.OutsideChangeHoldHours = 1000;
                    AssertEqual(168, settings.Access.OutsideChangeHoldHours, "clamped to a week");
                }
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

            cases.Add(CaseAsync("export_status_replaced_while_read", "An export's status is written over a status file another reader holds open, and over one the service itself is reading", TestTags.Positive, async () =>
            {
                string folder = TestTemp.NewDirectory("hosted-export-status");
                string status = Path.Combine(folder, "tex_1.json");
                File.WriteAllText(status, JsonSerializer.Serialize(new TenantExport { TenantId = "ten_1", Status = TenantExportStatusEnum.Running }));

                // A reader that opens the file without delete sharing, as File.ReadAllText does (an owner polling the
                // export, an indexer, a scanner). On Windows a plain replace failed with access denied, which failed the
                // export: E2E.TokenReveal hosted_provisioning_makes_the_portals_calls waited for it in vain.
                string next = status + ".tmp";
                File.WriteAllText(next, JsonSerializer.Serialize(new TenantExport { TenantId = "ten_1", Status = TenantExportStatusEnum.Completed }));
                Task replace;
                using (FileStream held = new FileStream(status, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    replace = TenantExportService.ReplaceAsync(next, status, CancellationToken.None);
                    await Task.Delay(300).ConfigureAwait(false);
                }

                await replace.ConfigureAwait(false);
                AssertEqual(TenantExportStatusEnum.Completed, (await TenantExportService.ReadStatusFileAsync(status, CancellationToken.None).ConfigureAwait(false))?.Status, "the newer status is in place");

                // The service's own read shares delete. Windows still refuses a rename over a file open that way, so the
                // replace retries there until the read ends; elsewhere it goes through at once. Either way it lands.
                File.WriteAllText(next, JsonSerializer.Serialize(new TenantExport { TenantId = "ten_1", Status = TenantExportStatusEnum.Failed }));
                Task replaceDuringOwnRead;
                using (FileStream ownRead = new FileStream(status, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    replaceDuringOwnRead = TenantExportService.ReplaceAsync(next, status, CancellationToken.None);
                    await Task.Delay(100).ConfigureAwait(false);
                }

                await replaceDuringOwnRead.ConfigureAwait(false);

                AssertEqual(TenantExportStatusEnum.Failed, (await TenantExportService.ReadStatusFileAsync(status, CancellationToken.None).ConfigureAwait(false))?.Status, "replaced during a read that shares delete");
            }));

            cases.Add(CaseAsync("export_polled_while_it_finishes_is_never_interrupted", "An export read and listed while it runs and ends is never reported interrupted by a restart", TestTags.Negative, async () =>
            {
                // A reader that took the status file while the export ran (Running), and checked whether it runs only
                // after the export ended and left the running set, reported a live export as abandoned by a restart:
                // E2E.TokenReveal hosted_provisioning_makes_the_portals_calls saw it on a loaded CI runner.
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.DataDirectory = TestTemp.NewDirectory("hosted-export-poll");
                    TenantExportService exports = new TenantExportService(testDb.Driver, settings, Logging());
                    TenantMetadata tenant = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Poll Co")).ConfigureAwait(false);
                    List<string> interrupted = new List<string>();
                    for (int round = 0; round < 30 && interrupted.Count == 0; round++)
                    {
                        TenantExport started = await exports.StartAsync(tenant.Id, null).ConfigureAwait(false);
                        using (CancellationTokenSource stop = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
                        {
                            List<Task> pollers = new List<Task>();
                            for (int p = 0; p < 4; p++)
                            {
                                bool listing = p % 2 == 0;
                                pollers.Add(Task.Run(async () =>
                                {
                                    while (!stop.IsCancellationRequested)
                                    {
                                        TenantExport? seen = listing
                                            ? (await exports.ListAsync(tenant.Id).ConfigureAwait(false)).FirstOrDefault(e => e.Id == started.Id)
                                            : await exports.ReadAsync(tenant.Id, started.Id).ConfigureAwait(false);
                                        if (seen == null) continue;
                                        if (seen.Status == TenantExportStatusEnum.Failed) lock (interrupted) interrupted.Add(round + ": " + seen.Error);
                                        if (seen.Status != TenantExportStatusEnum.Pending && seen.Status != TenantExportStatusEnum.Running) return;
                                    }
                                }));
                            }

                            await Task.WhenAll(pollers).ConfigureAwait(false);
                            AssertFalse(stop.IsCancellationRequested, "round " + round + " ends");
                        }
                    }

                    AssertEqual(0, interrupted.Count, "never reported failed: " + String.Join("; ", interrupted));
                    AssertTrue((await exports.ListAsync(tenant.Id).ConfigureAwait(false)).All(e => e.Status == TenantExportStatusEnum.Completed), "every export completed");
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

            cases.Add(CaseAsync("purge_takes_budgets_and_retrospectives", "Purging a tenant deletes its budgets and its retrospectives with their employees", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata gone = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Gone Co")).ConfigureAwait(false);
                    await testDb.Driver.Budgets.CreateAsync(new Budget { TenantId = gone.Id, Scope = BudgetScopeEnum.Tenant, Limit = 5 }).ConfigureAwait(false);
                    await testDb.Driver.LineageRetrospectives.SaveAsync(new LineageRetrospective { TenantId = gone.Id, LineageId = "lin_gone", RootLineageId = "lin_gone", EmployeeIds = new List<string> { "emp_gone" } }).ConfigureAwait(false);
                    UserMaster person = await testDb.Driver.Users.CreateAsync(new UserMaster(gone.Id, "person@gone.example", "password")).ConfigureAwait(false);
                    await testDb.Driver.Missions.CreateAsync(new Mission("done") { TenantId = gone.Id, UserId = person.Id, Status = MissionStatusEnum.Complete }).ConfigureAwait(false);
                    await testDb.Driver.Pipelines.CreateAsync(new Pipeline("own-pipeline") { TenantId = gone.Id }).ConfigureAwait(false);
                    await testDb.Driver.ConversationFolders.CreateAsync(new ConversationFolder { TenantId = gone.Id, UserId = person.Id, EmployeeId = "emp_gone", Name = "Private" }).ConfigureAwait(false);
                    TenantPurgeReceipt receipt = (await new TenantPurgeService(testDb.Driver, null, Logging()).PurgeAsync(gone.Id).ConfigureAwait(false))!;
                    foreach (string table in new[] { "conversation_folders", "budgets", "lineage_retrospectives", "lineage_retrospective_employees" })
                        AssertEqual(1L, receipt.Tables.Where(t => t.Table == table).Sum(t => t.Rows), table);
                }
            }));

            cases.Add(CaseAsync("retention_of_findings_and_messages", "A plan's own days for findings and messages are stored and shorten the server's, and another tenant keeps its records", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata plan = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Plan Co")).ConfigureAwait(false);
                    TenantMetadata longer = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Longer Co")).ConfigureAwait(false);
                    await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("No plan Co")).ConfigureAwait(false);
                    await testDb.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = plan.Id, FindingRetentionDays = 14, MessageRetentionDays = 3 }).ConfigureAwait(false);
                    await testDb.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = longer.Id, FindingRetentionDays = 400, MessageRetentionDays = 400 }).ConfigureAwait(false);
                    TenantEntitlements read = (await testDb.Driver.Tenants.ReadEntitlementsAsync(plan.Id).ConfigureAwait(false))!;
                    AssertEqual("14,3", read.FindingRetentionDays + "," + read.MessageRetentionDays);
                    AssertThrows<ArgumentOutOfRangeException>(() => new TenantEntitlements { FindingRetentionDays = -1 }, "never negative");

                    TenantRetentionPass pass = new TenantRetentionPass(testDb.Driver, new ArmadaSettings { DataRetentionDays = 0 }, Logging());
                    RecordingRetained findings = new RecordingRetained(TenantRetentionKindEnum.Findings, 90);
                    RecordingRetained messages = new RecordingRetained(TenantRetentionKindEnum.Messages, 90);
                    pass.Retained.Add(findings);
                    pass.Retained.Add(messages);
                    AssertEqual(2, await pass.RunAsync().ConfigureAwait(false));
                    AssertEqual(plan.Id + " 14", findings.Deleted.Single(), "the server's own pass does the 90 days of the others");
                    AssertEqual(plan.Id + " 3", messages.Deleted.Single());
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

            cases.Add(CaseAsync("usage_counts_releases_and_vault", "Tenant usage counts releases of the range, secrets, registries and tool servers of that tenant only", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    TenantMetadata one = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("One")).ConfigureAwait(false);
                    TenantMetadata two = await testDb.Driver.Tenants.CreateAsync(new TenantMetadata("Two")).ConfigureAwait(false);
                    foreach (string tenant in new[] { one.Id, one.Id, two.Id }) await testDb.Driver.Releases.CreateAsync(new Release { TenantId = tenant, Title = "r" }).ConfigureAwait(false);
                    await testDb.Driver.Registries.CreateAsync(new PackageRegistry { TenantId = one.Id, Name = "feed", Kind = RegistryKindEnum.Npm, Url = "http://127.0.0.1:9/" }).ConfigureAwait(false);
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.DataDirectory = TestTemp.NewDirectory("hosted-usage");
                    TenantProvisioningService provisioning = new TenantProvisioningService(testDb.Driver, settings, Logging());
                    DateTime now = DateTime.UtcNow;
                    TenantUsageSummary usage = await provisioning.GetUsageAsync(one.Id, null, now.AddMinutes(1)).ConfigureAwait(false);
                    AssertEqual("2 1 0 0", usage.ReleasesInRange + " " + usage.Registries + " " + usage.Secrets + " " + usage.ToolServers);
                    AssertEqual(0L, (await provisioning.GetUsageAsync(one.Id, now.AddDays(-3), now.AddDays(-2)).ConfigureAwait(false)).ReleasesInRange, "an earlier range");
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
            LoggingModule logging = LocalLogging.Create();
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

        private sealed class RecordingRetained : ITenantRetainedRecords
        {
            public List<string> Deleted { get; } = new List<string>();

            public TenantRetentionKindEnum Kind { get; }

            public int ServerDays { get; }

            public RecordingRetained(TenantRetentionKindEnum kind, int serverDays)
            {
                Kind = kind;
                ServerDays = serverDays;
            }

            public Task<int> DeleteBeforeAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default)
            {
                Deleted.Add(tenantId + " " + Math.Round((DateTime.UtcNow - beforeUtc).TotalDays));
                return Task.FromResult(1);
            }
        }
    }
}
