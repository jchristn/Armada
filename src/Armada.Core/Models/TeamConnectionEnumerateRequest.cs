namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A page of team connections. EmployeeId keeps those whose subtrees hold that employee.
    /// </summary>
    public class TeamConnectionEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only the connections that reach this employee, by ID: those of a subtree it is in.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Read the filters and paging from the query string. A value there overrides the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query value.</param>
        /// <exception cref="ArgumentNullException">Thrown when the getter is null.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
        }
    }
}
