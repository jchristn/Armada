namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for organization advice.
    /// </summary>
    public class OrganizationAdviceQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Only advice of this kind, or null for all.
        /// </summary>
        public OrganizationAdviceKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Only advice about this employee and those below it, by id, or null for every employee the caller may see.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with a first page of 100.
        /// </summary>
        public OrganizationAdviceQuery() : base(100)
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read paging and the filters from a query string. A value there wins over the body.
        /// </summary>
        /// <param name="queryGetter">Reads a query string value by name.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">Thrown when kind is not a kind of advice.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyPagingQuerystring(queryGetter);
            string? value = queryGetter("kind");
            if (!String.IsNullOrEmpty(value))
                Kind = EnumNames.TryParse(value.Trim(), true, out OrganizationAdviceKindEnum kind) ? kind
                    : throw new ArgumentException("kind must be one of " + String.Join(", ", Enum.GetNames<OrganizationAdviceKindEnum>()) + ".");
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value.Trim();
        }

        #endregion
    }
}
