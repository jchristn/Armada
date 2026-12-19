namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a delivery to a notification endpoint is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum NotificationDeliveryStateEnum
    {
        /// <summary>
        /// Waiting to be sent, or to be sent again.
        /// </summary>
        Pending,

        /// <summary>
        /// The endpoint answered with a 2xx status.
        /// </summary>
        Delivered,

        /// <summary>
        /// Every attempt failed, or the endpoint refused it.
        /// </summary>
        Failed,

        /// <summary>
        /// Not sent: the same event reached the endpoint within its cooldown.
        /// </summary>
        Suppressed
    }
}
