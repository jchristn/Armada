namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Paging and filters of an endpoint's delivery log. <see cref="EnumerationQuery.Status"/> is the delivery state.
    /// </summary>
    public class NotificationDeliveryQuery : EnumerationQuery
    {
        /// <summary>
        /// Deliveries of this event, or null.
        /// </summary>
        public string? EventName { get; set; } = null;

        /// <summary>
        /// Apply the query string over the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query string value.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("eventName");
            if (!String.IsNullOrEmpty(value)) EventName = value;
        }
    }
}
