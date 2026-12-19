namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// List the channel links of the tenant.
    /// </summary>
    public class ChatLinkEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only links of this connection.
        /// </summary>
        public string? ConnectionId { get; set; } = null;

        /// <summary>
        /// Only links of this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Read the filter from a query string.
        /// </summary>
        /// <param name="queryGetter">Reads one query parameter.</param>
        /// <exception cref="ArgumentNullException">Thrown when the getter is null.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("connectionId");
            if (!String.IsNullOrEmpty(value)) ConnectionId = value;
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
        }
    }
}
