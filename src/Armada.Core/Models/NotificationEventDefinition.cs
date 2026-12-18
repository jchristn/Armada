namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One event a notification endpoint can subscribe to.
    /// </summary>
    public class NotificationEventDefinition
    {
        /// <summary>
        /// Name, dotted lower case.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// Severity.
        /// </summary>
        public NotificationEventSeverityEnum Severity { get; set; } = NotificationEventSeverityEnum.Info;

        /// <summary>
        /// What raises it.
        /// </summary>
        public string Description { get; set; } = String.Empty;
    }
}
