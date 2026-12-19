namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How serious a notification event is. An endpoint receives the events at or above its minimum.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum NotificationEventSeverityEnum
    {
        /// <summary>
        /// Worth knowing.
        /// </summary>
        Info,

        /// <summary>
        /// Something needs attention soon.
        /// </summary>
        Warning,

        /// <summary>
        /// Work is stopped or at risk now.
        /// </summary>
        Critical
    }
}
