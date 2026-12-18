namespace Armada.Core.Models
{
    /// <summary>
    /// What a run is told about itself: the employee it works as, what that employee may do, and the work it belongs to.
    /// </summary>
    public sealed class EmployeeSelf
    {
        /// <summary>
        /// The employee, with its definition.
        /// </summary>
        public Employee Employee { get; set; } = new Employee();

        /// <summary>
        /// What it may do without asking, with the limits, and what it would ask for.
        /// </summary>
        public AuthorityPreview Authority { get; set; } = new AuthorityPreview();

        /// <summary>
        /// The mission of this run, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The conversation of this run, or null.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The turn of this run, or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The lineage this run belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;
    }
}
