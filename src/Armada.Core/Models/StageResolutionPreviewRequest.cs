namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Whose dispatch to preview the stages of a pipeline for.
    /// </summary>
    public class StageResolutionPreviewRequest
    {
        /// <summary>
        /// Employee (id or name) that would dispatch, such as an executive, or null for a person. A run of an employee
        /// previews its own dispatch when it names none.
        /// </summary>
        public string? DispatchingEmployee { get; set; } = null;

        /// <summary>
        /// Employee (id or name) the voyage would assign to every stage, or null.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the voyage would ask for, or null.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;
    }
}
