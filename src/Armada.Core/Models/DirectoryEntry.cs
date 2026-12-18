namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// An employee as the directory lists it (AG-3.9): who it is, what it does, and how the one who searched reaches it.
    /// </summary>
    public class DirectoryEntry
    {
        /// <summary>
        /// Employee ID.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Handle.
        /// </summary>
        public string? Handle { get; set; } = null;

        /// <summary>
        /// Job title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What it does. Set when the searcher reads the employee in full: a manager above it, an employee below it, a shared
        /// employee, one a team connection reaches, or any employee for a person.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Duties.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum> Duties { get; set; } = new List<DutyEnum>();

        /// <summary>
        /// Names of its skills: attached ones and those that reach it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Skills { get; set; } = new List<string>();

        /// <summary>
        /// The tags of its Agent Card.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Tags { get; set; } = new List<string>();

        /// <summary>
        /// Whether any organization may give it work.
        /// </summary>
        public bool Shared { get; set; } = false;

        /// <summary>
        /// Whether it holds an office.
        /// </summary>
        public bool HasOffice { get; set; } = false;

        /// <summary>
        /// Its manager, or null for the top of an organization.
        /// </summary>
        public string? ManagerEmployeeId { get; set; } = null;

        /// <summary>
        /// Name of its manager.
        /// </summary>
        public string? ManagerName { get; set; } = null;

        /// <summary>
        /// Whether the searcher reads it in full; otherwise the description is left out.
        /// </summary>
        public bool Full { get; set; } = false;

        /// <summary>
        /// How the searcher reaches it, or null when a person searched from no employee.
        /// </summary>
        public DirectoryReach? Reach { get; set; } = null;
    }
}
