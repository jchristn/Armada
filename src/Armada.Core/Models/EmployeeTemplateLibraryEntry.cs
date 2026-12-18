namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One role of the library that ships with Armada. Importing it adds it to the tenant's templates.
    /// </summary>
    public class EmployeeTemplateLibraryEntry
    {
        /// <summary>
        /// Library name, for example software-engineer.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Job title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Group of roles.
        /// </summary>
        public string? Category { get; set; } = null;

        /// <summary>
        /// The one-line purpose of the role.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Duties of the role that this version has.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum> Duties { get; set; } = new List<DutyEnum>();

        /// <summary>
        /// Duties of the role that a later version adds.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> PlannedDuties { get; set; } = new List<string>();

        /// <summary>
        /// Library name of the role it reports to, or null for the top role.
        /// </summary>
        public string? ReportsTo { get; set; } = null;

        /// <summary>
        /// Place in the order a whole company is hired in: every role comes after the one it reports to.
        /// </summary>
        public int Order { get; set; } = 0;

        /// <summary>
        /// Whether the tenant has added it already.
        /// </summary>
        public bool Added { get; set; } = false;

        /// <summary>
        /// The whole file, front matter included. Set when one entry is read.
        /// </summary>
        public string? Markdown { get; set; } = null;
    }
}
