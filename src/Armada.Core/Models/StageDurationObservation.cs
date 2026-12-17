namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Observed stage duration of one captain for one employee over its most recent completed stages (R17-5.17).
    /// </summary>
    public sealed class StageDurationObservation
    {
        /// <summary>Captain identifier.</summary>
        public string CaptainId { get; set; } = "";

        /// <summary>Employee of the stages.</summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>The employee (emp_), or null for a row that names none.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Duty of the stages, or null when unknown.</summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>Completed stages found (at most the window).</summary>
        public int Samples { get; set; } = 0;

        /// <summary>Median stage duration in milliseconds, or null without samples.</summary>
        public long? P50Ms { get; set; } = null;

        /// <summary>95th percentile stage duration in milliseconds, or null without samples.</summary>
        public long? P95Ms { get; set; } = null;

        /// <summary>
        /// Whether there are enough samples (<see cref="Armada.Core.Services.StageSpeedService.MinimumSamples"/>) for routing
        /// to compare this captain's speed for the employee.
        /// </summary>
        public bool Ranked { get; set; } = false;

        /// <summary>Median of the ranked captains' p50 for this employee, or null when fewer than two captains are ranked.</summary>
        public long? FleetMedianMs { get; set; } = null;

        /// <summary>
        /// Whether this captain is slow for the employee: its p50 is more than
        /// <see cref="Armada.Core.Services.StageSpeedService.SlowFactor"/> times the fleet median.
        /// </summary>
        public bool Slow { get; set; } = false;
    }
}
