namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for the list of hire requests, newest first. Status is a proposal state (Pending, Executed,
    /// Rejected, Failed, Expired).
    /// </summary>
    public class HireRequestEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only the requests of this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only requests in this state, or null for every state.
        /// </summary>
        public new ProposalStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Apply the filters of a query string over the ones in the body.
        /// </summary>
        /// <param name="queryGetter">Reads one value of the query string.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="queryGetter"/> is null.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("status");
            if (!String.IsNullOrEmpty(value))
                Status = EnumNames.TryParse(value.Trim(), true, out ProposalStatusEnum status) ? status : throw new ArgumentException("status must be one of " + String.Join(", ", Enum.GetNames<ProposalStatusEnum>()) + ".");
        }
    }
}
