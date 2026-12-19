namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters for a list of escalations.
    /// </summary>
    public class EscalationCriteria
    {
        /// <summary>
        /// State, or null for all.
        /// </summary>
        public EscalationStateEnum? State { get; set; } = null;

        /// <summary>
        /// Who it waits for or who answered, or null.
        /// </summary>
        public EscalationLevelEnum? Level { get; set; } = null;

        /// <summary>
        /// The employee that raised it or that it waits for, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Voyage, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Mission, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Ids to leave out, or null.
        /// </summary>
        internal HashSet<string>? ExcludeIds { get; set; } = null;

        /// <summary>
        /// An employee whose run reads: only what it raised or holds. Null for a person.
        /// </summary>
        public string? ReaderEmployeeId { get; set; } = null;

        /// <summary>
        /// True for only those the viewer may answer: a reader of an office who may not approve is left out.
        /// </summary>
        public bool AnswerableOnly { get; set; } = false;
    }
}
