namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.14: the track record of an employee per duty, captain, model and revision, computed from the stage outcomes.
    /// Runs on the configured provider.
    /// </summary>
    public sealed class EmployeeTrackRecordSuite : IArmadaTestSuite
    {
        private const string _Suite = "Database.EmployeeTrackRecords";
        private static readonly string _Tenant = Constants.DefaultTenantId;

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(_Suite, "Employee track record (AG-1.14)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(_Suite, "counts_weights_and_verdicts", "Attempts are counted per captain, model and revision, halved per half-life, and a Judge verdict is charged to the work it reviewed", CountsAsync, tags: new List<string> { TestTags.Positive, TestTags.Database }),
                new TestCaseDescriptor(_Suite, "refresh_replaces", "A second refresh gives the same rows, rows of outcomes that are gone disappear, and another tenant's rows stay", RefreshAsync, tags: new List<string> { TestTags.Positive, TestTags.Database })
            });
        }

        private static async Task CountsAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("trackrecord", token: ct);
            using DatabaseDriver db = Driver(isolated);
            await db.InitializeAsync(ct);
            DateTime now = DateTime.UtcNow;
            StageOutcome work = await StoreAsync(db, Outcome("msn_a", "emp_worker", "Worker", DutyEnum.Build, "erv_1", now.AddMinutes(-30)), ct);
            StageOutcome old = Outcome("msn_b", "emp_worker", "Worker", DutyEnum.Build, "erv_1", now.AddDays(-14));
            old.FailureKind = MissionFailureKindEnum.NoOp;
            old.Disposition = StageDispositionEnum.Failed;
            await StoreAsync(db, old, ct);
            await StoreAsync(db, Outcome("msn_c", "emp_worker", "Worker", DutyEnum.Build, "erv_2", now.AddMinutes(-20)), ct);
            StageOutcome evaluation = Outcome("msn_d", "emp_worker", "Worker", DutyEnum.Build, "erv_1", now.AddMinutes(-10));
            evaluation.IsEvaluation = true;
            await StoreAsync(db, evaluation, ct);
            await StoreAsync(db, Outcome("msn_e", null, "Nobody", DutyEnum.Build, null, now.AddMinutes(-10)), ct);
            StageOutcome judge = Outcome("msn_judge", "emp_judge", "Judge", DutyEnum.Judge, "erv_j", now.AddMinutes(-5));
            judge.JudgeVerdict = "PASS";
            judge.ReviewedMissionId = work.MissionId;
            await StoreAsync(db, judge, ct);

            await new EmployeeTrackRecordService(db).RefreshAsync(_Tenant, 14, ct);
            List<EmployeeTrackRecord> records = await db.EmployeeTrackRecords.EnumerateAsync(_Tenant, "emp_worker", ct);
            AssertEqual(2, records.Count, "one row per revision");
            EmployeeTrackRecord first = records.Single(r => r.RevisionId == "erv_1");
            AssertEqual(DutyEnum.Build, first.Duty);
            AssertEqual("cpt_track", first.CaptainId);
            AssertEqual("test-model", first.Model);
            AssertEqual(2L, first.SampleCount, "an evaluation run is left out");
            AssertEqual(1L, first.SuccessCount);
            AssertEqual(1L, first.NoOpCount);
            AssertTrue(Math.Abs(first.SampleWeight - 1.5) < 0.01, "one half-life weighs half: " + first.SampleWeight);
            AssertEqual(1L, first.JudgedCount);
            AssertEqual(1L, first.JudgePassCount);
            AssertEqual(14, first.HalfLifeDays);
            AssertTrue(first.FirstOutcomeUtc < first.LastOutcomeUtc, "first and last");
            AssertEqual(0L, records.Single(r => r.RevisionId == "erv_2").JudgedCount, "the verdict belongs to the work reviewed");
            AssertEqual(1, (await db.EmployeeTrackRecords.EnumerateAsync(_Tenant, "emp_judge", ct)).Count);
        }

        private static async Task RefreshAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("trackrefresh", token: ct);
            using DatabaseDriver db = Driver(isolated);
            await db.InitializeAsync(ct);
            TenantMetadata other = await db.Tenants.CreateAsync(new TenantMetadata("other"), ct);
            await StoreAsync(db, Outcome("msn_a", "emp_worker", "Worker", DutyEnum.Build, "erv_1", DateTime.UtcNow.AddMinutes(-30)), ct);
            StageOutcome foreign = Outcome("msn_o", "emp_other", "Worker", DutyEnum.Build, "erv_o", DateTime.UtcNow.AddMinutes(-30));
            foreign.TenantId = other.Id;
            await StoreAsync(db, foreign, ct);
            EmployeeTrackRecordService service = new EmployeeTrackRecordService(db);
            await service.RefreshAllAsync(14, ct);
            await service.RefreshAllAsync(14, ct);
            AssertEqual(1L, (await db.EmployeeTrackRecords.EnumerateAsync(_Tenant, "emp_worker", ct)).Single().SampleCount, "counted once");
            AssertEqual(0, (await db.EmployeeTrackRecords.EnumerateAsync(_Tenant, "emp_other", ct)).Count, "each tenant sees its own");

            await isolated.QueryStringsAsync("DELETE FROM stage_outcomes WHERE tenant_id = '" + _Tenant + "'", ct);
            await service.RefreshAsync(_Tenant, 14, ct);
            AssertEqual(0, (await db.EmployeeTrackRecords.EnumerateAsync(_Tenant, "emp_worker", ct)).Count);
            AssertEqual(1, (await db.EmployeeTrackRecords.EnumerateAsync(other.Id, "emp_other", ct)).Count, "the other tenant's rows stay");
        }

        private static StageOutcome Outcome(string missionId, string? employeeId, string name, DutyEnum duty, string? revision, DateTime ended)
        {
            return new StageOutcome
            {
                TenantId = _Tenant, MissionId = missionId, EmployeeId = employeeId, EmployeeName = name, Duty = duty, RevisionId = revision,
                CaptainId = "cpt_track", Runtime = AgentRuntimeEnum.ClaudeCode, Model = "test-model", Disposition = StageDispositionEnum.Completed, EndedUtc = ended
            };
        }

        private static Task<StageOutcome> StoreAsync(DatabaseDriver db, StageOutcome outcome, CancellationToken ct)
        {
            return db.StageOutcomes.CreateAsync(outcome, ct);
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return DatabaseDriverFactory.Create(isolated.Settings, logging);
        }
    }
}
