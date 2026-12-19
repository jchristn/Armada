namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// List chat connections.
    /// </summary>
    public class ChatConnectionEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only connections to this service.
        /// </summary>
        public ChatProviderEnum? Provider { get; set; } = null;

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
            string? value = queryGetter("provider");
            if (!String.IsNullOrEmpty(value)) Provider = EnumFilter.Parse<ChatProviderEnum>("provider", value);
        }
    }
}
