namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Who would do one stage of a pipeline, and why.
    /// </summary>
    public class StageResolutionLine
    {
        /// <summary>
        /// Order of the stage in the pipeline.
        /// </summary>
        public int Order { get; set; } = 0;

        /// <summary>
        /// Duty of the stage, or null.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Employee that would do it, or null when none would.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Name of that employee, or the name the stage gives when no employee has it.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// What decided it.
        /// </summary>
        public StageEmployeeSourceEnum Source { get; set; } = StageEmployeeSourceEnum.None;

        /// <summary>
        /// Why, in plain words.
        /// </summary>
        public string Explanation { get; set; } = "";
    }
}
