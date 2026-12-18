namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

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

        /// <summary>
        /// Its managers, nearest first, with the way to reach each (AG-3.9).
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DirectoryEntry> Managers { get; set; } = new List<DirectoryEntry>();

        /// <summary>
        /// The employees that report to it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DirectoryEntry> DirectReports { get; set; } = new List<DirectoryEntry>();

        /// <summary>
        /// Names of its skills: attached ones and those that reach it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Skills { get; set; } = new List<string>();
    }
}
