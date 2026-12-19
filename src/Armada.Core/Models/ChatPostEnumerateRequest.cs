namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// List what Armada posted, or tried to.
    /// </summary>
    public class ChatPostEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only posts of this connection.
        /// </summary>
        public string? ConnectionId { get; set; } = null;

        /// <summary>
        /// Only posts in this state.
        /// </summary>
        public ChatPostStateEnum? State { get; set; } = null;

        /// <summary>
        /// Read the filter from a query string.
        /// </summary>
        /// <param name="queryGetter">Reads one query parameter.</param>
        /// <exception cref="ArgumentNullException">Thrown when the getter is null.</exception>
        /// <exception cref="ArgumentException">A filter value is not valid.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("connectionId");
            if (!String.IsNullOrEmpty(value)) ConnectionId = value;
            value = queryGetter("state");
            if (!String.IsNullOrEmpty(value)) State = EnumFilter.Parse<ChatPostStateEnum>("state", value);
        }
    }
}
