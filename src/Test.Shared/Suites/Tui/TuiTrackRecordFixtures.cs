namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// A reviewer with a track record and the plan of a measurement (AG-7.15).
    /// </summary>
    internal static class TuiTrackRecordFixtures
    {
        /// <summary>
        /// The server.
        /// </summary>
        /// <param name="record">Track record it answers.</param>
        /// <param name="regular">Whether the signed-in person is no administrator.</param>
        public static StubHttpHandler Server(EmployeeTrackRecordReport record, bool regular = false)
        {
            StubHttpHandler stub = regular ? TuiEntityFixtures.RegularUserServer() : TuiEntityFixtures.Server();
            stub.Page("/api/v1/employees/enumerate", "[" + ArmadaJson.Serialize(Judge()) + "]");
            stub.Json("GET", "/api/v1/employees/emp_judge", ArmadaJson.Serialize(Judge()));
            stub.Json("GET", "/api/v1/employees/emp_judge/track-record", ArmadaJson.Serialize(record));
            stub.Page("/api/v1/employees/emp_judge/revisions/enumerate", "[]");
            stub.Page("/api/v1/employees/emp_judge/authority/enumerate", "[]");
            stub.Page("/api/v1/trials/enumerate", "[]");
            stub.Json("GET", "/api/v1/captains", TuiEntityFixtures.Page("{\"Id\":\"cpt_1\",\"Name\":\"Ada\"}"));
            stub.Json("GET", "/api/v1/battery/runs", TuiEntityFixtures.Page());
            stub.Json("POST", "/api/v1/battery/reviewer-runs", ArmadaJson.Serialize(Plan()));
            return stub;
        }

        /// <summary>
        /// The reviewer.
        /// </summary>
        public static Employee Judge()
        {
            return new Employee("Judge", "employee.judge") { Id = "emp_judge", TenantId = "ten_default", CurrentRevisionId = "erv_2", Duties = new List<DutyEnum> { DutyEnum.Judge } };
        }

        /// <summary>
        /// Nothing measured and nothing done.
        /// </summary>
        public static EmployeeTrackRecordReport Nothing()
        {
            return new EmployeeTrackRecordReport { EmployeeId = "emp_judge", EmployeeName = "Judge" };
        }

        /// <summary>
        /// Few seeded defects on an earlier definition, no clean change answered, and many settled findings.
        /// </summary>
        public static EmployeeTrackRecordReport Record()
        {
            EmployeeTrackRecordReport record = Nothing();
            record.Detection.Add(new ReviewerDetection
            {
                EmployeeId = "emp_judge", Duty = DutyEnum.Judge, CaptainId = "cpt_1", ModelIdentity = "model:gpt-6.1", RevisionId = "erv_1", DefectiveChanges = 8, Unreviewed = 2,
                DetectionRate = TrackRecordRate.From(15, 15), FalsePositiveRate = TrackRecordRate.From(0, 0), FirstReviewUtc = DateTime.UtcNow.AddDays(-2), LastReviewUtc = DateTime.UtcNow.AddDays(-1)
            });
            record.Findings = new FindingTally { Raised = 150, Upheld = 140, NotUpheld = 9, Unsettled = 1 };
            record.Precision = TrackRecordRate.From(140, 150);
            return record;
        }

        /// <summary>
        /// What a measurement would run.
        /// </summary>
        public static ReviewerBatteryResult Plan()
        {
            ReviewerBatteryResult plan = new ReviewerBatteryResult { Preview = true, ReviewsPerRun = 48 };
            plan.Runs.Add(new ReviewerBatteryRun { EmployeeId = "emp_judge", EmployeeName = "Judge", CaptainId = "cpt_1", CaptainName = "Ada", EstimatedTokens = 1200000, EstimatedFromReviews = 16 });
            return plan;
        }
    }
}
