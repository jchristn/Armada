namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What <see cref="Armada.Core.Services.StageEmployeeResolver"/> decides from: the employees that were looked up and
    /// the names and duties the work gives.
    /// </summary>
    public class StageEmployeeFacts
    {
        /// <summary>
        /// Name the mission or voyage assigns, or null.
        /// </summary>
        public string? AssignedName { get; set; } = null;

        /// <summary>
        /// Employee that name or id found, or null.
        /// </summary>
        public Employee? Assigned { get; set; } = null;

        /// <summary>
        /// Duty the mission or voyage asks for, or null.
        /// </summary>
        public DutyEnum? AssignedDuty { get; set; } = null;

        /// <summary>
        /// Name the pipeline stage gives, or null.
        /// </summary>
        public string? StageName { get; set; } = null;

        /// <summary>
        /// Employee the stage names, or null when there is none to see or it is retired.
        /// </summary>
        public Employee? StageEmployee { get; set; } = null;

        /// <summary>
        /// Duty of the stage, or null.
        /// </summary>
        public DutyEnum? StageDuty { get; set; } = null;

        /// <summary>
        /// Shared built-in employee that holds the duty asked for, or null.
        /// </summary>
        public Employee? BuiltIn { get; set; } = null;

        /// <summary>
        /// Employee nearest to the dispatching employee, in its subtree, that holds the duty of the stage, or null.
        /// </summary>
        public Employee? Nearest { get; set; } = null;

        /// <summary>
        /// Why the nearest employee was chosen over others as near, or null.
        /// </summary>
        public string? NearestReason { get; set; } = null;

        /// <summary>
        /// Shared employee that holds the duty of the stage, or null.
        /// </summary>
        public Employee? Shared { get; set; } = null;
    }
}
