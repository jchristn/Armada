namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Services;

    /// <summary>
    /// Notification webhooks in the words a person uses. Thread-safe: no state.
    /// </summary>
    public static class NotificationText
    {
        /// <summary>
        /// What became of a delivery.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>English label.</returns>
        public static string State(NotificationDeliveryStateEnum state)
        {
            switch (state)
            {
                case NotificationDeliveryStateEnum.Pending: return "On its way";
                case NotificationDeliveryStateEnum.Delivered: return "Arrived";
                case NotificationDeliveryStateEnum.Suppressed: return "Not repeated";
                default: return state.ToString();
            }
        }

        /// <summary>
        /// Theme status of a delivery.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Status name, empty for one that asks for no attention.</returns>
        public static string Status(NotificationDeliveryStateEnum state)
        {
            return state == NotificationDeliveryStateEnum.Delivered ? "Complete" : state == NotificationDeliveryStateEnum.Failed ? "Failed" : state == NotificationDeliveryStateEnum.Pending ? "Running" : "";
        }

        /// <summary>
        /// What is sent from which severity on.
        /// </summary>
        /// <param name="severity">Lowest severity sent.</param>
        /// <returns>English label.</returns>
        public static string From(NotificationEventSeverityEnum severity)
        {
            return severity == NotificationEventSeverityEnum.Info ? "Everything" : severity == NotificationEventSeverityEnum.Warning ? "Warnings and worse" : "Only what is critical";
        }

        /// <summary>
        /// The events a webhook gets, in a line.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="events">Event names.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Events(ITextLocalizer loc, IReadOnlyCollection<string> events)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(events);
            return events.Contains(NotificationEventCatalog.All) ? loc.T("All events") : String.Join(", ", events);
        }
    }
}
