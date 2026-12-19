namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What a test request to a notification endpoint did.
    /// </summary>
    public class NotificationTestResult
    {
        /// <summary>
        /// The delivery recorded for the test.
        /// </summary>
        public NotificationDelivery Delivery { get; set; } = new NotificationDelivery();

        /// <summary>
        /// Whether the endpoint accepted it.
        /// </summary>
        public bool Delivered => Delivery.State == NotificationDeliveryStateEnum.Delivered;
    }
}
