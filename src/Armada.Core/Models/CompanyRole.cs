namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One place in the company structure every tenant starts with (the CEO, a VP, a manager or a built-in employee with a
    /// duty): its name, title, duties, manager and the name it had before 2.0's company structure. Rows are kept in
    /// <see cref="Armada.Core.Services.Organization.CompanyStructure"/>. Immutable.
    /// </summary>
    public sealed class CompanyRole
    {
        #region Public-Members

        /// <summary>
        /// Stable key of the role, for example <c>vp-engineering</c>. Never shown as a name.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Name the employee holding the role gets.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Job title.
        /// </summary>
        public string Title { get; init; } = "";

        /// <summary>
        /// Description.
        /// </summary>
        public string Description { get; init; } = "";

        /// <summary>
        /// The description Armada gave the holder before the company structure, which the new one replaces; a person's own
        /// description stays. Null when Armada gave the same or none.
        /// </summary>
        public string? PreviousDescription { get; init; } = null;

        /// <summary>
        /// The description Armada gave before <see cref="PreviousDescription"/>, or null when there was only one.
        /// </summary>
        public string? OlderDescription { get; init; } = null;

        /// <summary>
        /// Duties of a new holder. A staff role's own duty comes first; the seeding gives an existing holder each further one once.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One per DutyEnum value")]
        public IReadOnlyList<DutyEnum> Duties { get; init; } = Array.Empty<DutyEnum>();

        /// <summary>
        /// Key of the role it reports to, or null for the executive.
        /// </summary>
        public string? ManagerKey { get; init; } = null;

        /// <summary>
        /// Prompt template of a new holder.
        /// </summary>
        public string PromptTemplateName { get; init; } = "";

        /// <summary>
        /// The name the built-in employee had before the company structure, or null for a role that is new. An old name keeps
        /// finding the employee that holds the role.
        /// </summary>
        public string? PreviousName { get; init; } = null;

        /// <summary>
        /// True for the executive people talk to: the built-in employee with an office.
        /// </summary>
        public bool IsExecutive { get; init; } = false;

        /// <summary>
        /// The duty that identifies the built-in employee holding a staff role (the shared built-in employee of the duty in
        /// <see cref="Armada.Core.Services.DutyCatalog"/>), or null for the executive and the managers, which are found by their
        /// prompt template.
        /// </summary>
        public DutyEnum? StaffDuty { get; init; } = null;

        /// <summary>
        /// True for a role the company structure adds: the seeding of a tenant that has not adopted it yet never creates it,
        /// only the reorganization does.
        /// </summary>
        public bool AddedByCompanyStructure { get; init; } = false;

        /// <summary>
        /// True for a manager role (VP or manager), found by its prompt template.
        /// </summary>
        public bool IsManager
        {
            get { return !IsExecutive && StaffDuty == null; }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="key">Stable key.</param>
        /// <param name="name">Name.</param>
        /// <exception cref="ArgumentNullException">Thrown when the key or the name is missing.</exception>
        public CompanyRole(string key, string name)
        {
            if (String.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            Key = key;
            Name = name;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a description is one Armada wrote before the present one, so the present one replaces it.
        /// </summary>
        /// <param name="description">Description of the holder.</param>
        /// <returns>True for an earlier text of Armada, false for a person's own or none.</returns>
        public bool WasDescribedAs(string? description)
        {
            return description != null
                && (String.Equals(description, PreviousDescription, StringComparison.Ordinal) || String.Equals(description, OlderDescription, StringComparison.Ordinal));
        }

        #endregion
    }
}
