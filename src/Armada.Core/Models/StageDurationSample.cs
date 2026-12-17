namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One completed stage attempt's duration, for a captain and an employee (R17-5.17).
    /// </summary>
    public sealed class StageDurationSample
    {
        /// <summary>Captain that ran the stage.</summary>
        public string CaptainId { get; set; } = "";

        /// <summary>Employee of the stage.</summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>The employee (emp_), or null for a row that names none.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Duty of the stages, or null when unknown.</summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>Duration in milliseconds.</summary>
        public long DurationMs { get; set; } = 0;
    }
}
