namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// List peers.
    /// </summary>
    public class A2APeerEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only peers in this state. Removed peers are listed only when asked for.
        /// </summary>
        public A2APeerStateEnum? State { get; set; } = null;

        /// <summary>
        /// Read the filter from a query string.
        /// </summary>
        /// <param name="queryGetter">Reads one query parameter.</param>
        /// <exception cref="ArgumentNullException">Thrown when the getter is null.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("state");
            if (!String.IsNullOrEmpty(value) && Enum.TryParse(value, true, out A2APeerStateEnum state)) State = state;
        }
    }
}
