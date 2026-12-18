namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// An open request of an employee, as a manager above it sees it.
    /// </summary>
    public sealed class TeamRequest
    {
        /// <summary>
        /// Proposal identifier.
        /// </summary>
        public string ProposalId { get; set; } = "";

        /// <summary>
        /// The employee that asked.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// The tool it wants to call.
        /// </summary>
        public string ToolName { get; set; } = "";

        /// <summary>
        /// What the call would do.
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// Why it asks, in its own words, or null.
        /// </summary>
        public string? ReasonText { get; set; } = null;

        /// <summary>
        /// The authority it lacks, or null.
        /// </summary>
        public AuthorityKindEnum? MissingKind { get; set; } = null;

        /// <summary>
        /// When it asked (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Whether the manager may take it on.
        /// </summary>
        public bool CanTakeOn { get; set; } = false;

        /// <summary>
        /// Why the manager may not take it on, or null.
        /// </summary>
        public string? WhyNot { get; set; } = null;
    }
}
