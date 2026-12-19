namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// List linked chat accounts: the caller's own, or every one of the tenant for its admin.
    /// </summary>
    public class ChatPersonEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only accounts of this connection.
        /// </summary>
        public string? ConnectionId { get; set; } = null;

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
        }
    }
}
