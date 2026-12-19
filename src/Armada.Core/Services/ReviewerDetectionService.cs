namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Whether the reviewers catch defects (AG-7.15): stores what each review of a seeded change found, and reads the track record
    /// those rows make.
    /// </summary>
    public class ReviewerDetectionService
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public ReviewerDetectionService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Whether a battery task measures a reviewer: a verifying employee does it, and its answer is checked against seeded items.
        /// </summary>
        /// <param name="task">Battery task.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">task is null.</exception>
        public static bool Measures(BatteryTaskDefinition task)
        {
            ArgumentNullException.ThrowIfNull(task);
            return task.Grader?.Type == BatteryGraderTypeEnum.SeededSet && DutyCatalog.For(DutyResolver.OfName(task.EmployeeName)).Verifies;
        }

        /// <summary>
        /// Key of a measured rate: a captain and the model it ran. A captain that changes its model starts unmeasured.
        /// </summary>
        /// <param name="captainId">Captain.</param>
        /// <param name="modelIdentity">Identity of its model.</param>
        /// <returns>The key.</returns>
        public static string RateKey(string captainId, string modelIdentity)
        {
            return captainId + "\n" + modelIdentity;
        }

        /// <summary>
        /// What a graded battery result says about its reviewer, or null when the task measures none, could not run, or names no employee.
        /// </summary>
        /// <param name="task">Battery task.</param>
        /// <param name="result">Graded result.</param>
        /// <param name="captain">Captain that ran it.</param>
        /// <param name="endpoint">Model endpoint of the captain, or null.</param>
        /// <param name="mission">Mission that reviewed, or null.</param>
        /// <returns>The review, or null.</returns>
        /// <exception cref="ArgumentNullException">task, result or captain is null.</exception>
        public static ReviewDetection? Of(BatteryTaskDefinition task, BatteryTaskResult result, Captain captain, ModelEndpoint? endpoint, Mission? mission)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(result);
            ArgumentNullException.ThrowIfNull(captain);
            if (!Measures(task) || result.Outcome == BatteryTaskOutcomeEnum.CouldNotRun) return null;
            if (String.IsNullOrEmpty(result.TenantId) || String.IsNullOrEmpty(result.EmployeeId)) return null;
            BatteryGradeDetails details = result.Details;
            int seeded = task.Grader!.Seeded.Count;
            bool reviewed = details.Verdict != null || details.FindingCount > 0 || details.Matched.Count > 0;
            bool passed = String.Equals(details.Verdict, "PASS", StringComparison.Ordinal);
            return new ReviewDetection
            {
                TenantId = result.TenantId,
                EmployeeId = result.EmployeeId,
                Duty = mission?.Duty ?? DutyResolver.OfName(task.EmployeeName),
                CaptainId = captain.Id,
                ModelIdentity = JudgeStrengthRule.ModelIdentity(captain, endpoint),
                RevisionId = mission?.RevisionId,
                RunId = result.RunId,
                PackId = result.PackId,
                TaskId = result.TaskId,
                MissionId = result.MissionId,
                Reviewed = reviewed,
                SeededCount = seeded,
                DetectedCount = Math.Min(details.Matched.Count, seeded),
                FalseFindingCount = details.FalsePositiveCount,
                CleanFlagged = reviewed && seeded == 0 && (details.Verdict != null ? !passed : details.FalsePositiveCount > 0)
            };
        }

        /// <summary>
        /// Why a reviewer is not accepted as the last word on work of a tier, or null when it is: the tier has no minimum, the reviewer
        /// was never measured on this captain and model, or its rate is high enough.
        /// </summary>
        /// <param name="rate">Measured detection rate, or null.</param>
        /// <param name="minimum">The minimum for the tier, or null.</param>
        /// <returns>The reason, or null.</returns>
        public static string? Refusal(TrackRecordRate? rate, double? minimum)
        {
            if (!minimum.HasValue || rate?.Rate == null || rate.Rate.Value >= minimum.Value) return null;
            return "found " + rate.Count + " of " + rate.Of + " seeded defects, below the minimum detection rate of " + minimum.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The track record of an employee.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The track record.</returns>
        /// <exception cref="ArgumentNullException">employee is null.</exception>
        public async Task<EmployeeTrackRecordReport> ReadAsync(Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            string tenantId = employee.TenantId ?? Constants.DefaultTenantId;
            FindingTally findings = await _Database.Findings.TallyAsync(employee.Id, token).ConfigureAwait(false);
            return new EmployeeTrackRecordReport
            {
                EmployeeId = employee.Id,
                EmployeeName = employee.Name,
                Records = (await _Database.EmployeeTrackRecords.EnumerateAsync(tenantId, employee.Id, token).ConfigureAwait(false)).Take(CollectionLimits.MaxConfigItems).ToList(),
                Detection = await _Database.ReviewDetections.SummarizeAsync(tenantId, employee.Id, CollectionLimits.MaxConfigItems, token).ConfigureAwait(false),
                Findings = findings,
                Precision = TrackRecordRate.From(findings.Upheld, findings.Raised)
            };
        }
    }
}
