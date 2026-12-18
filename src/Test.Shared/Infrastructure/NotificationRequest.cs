namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// One request a <see cref="NotificationListener"/> received.
    /// </summary>
    public sealed class NotificationRequest
    {
        /// <summary>
        /// Body.
        /// </summary>
        public string Body { get; set; } = "";

        /// <summary>
        /// X-Armada-Signature.
        /// </summary>
        public string? Signature { get; set; } = null;

        /// <summary>
        /// X-Armada-Event.
        /// </summary>
        public string? EventName { get; set; } = null;

        /// <summary>
        /// X-Armada-Delivery.
        /// </summary>
        public string? DeliveryId { get; set; } = null;

        /// <summary>
        /// Authorization header.
        /// </summary>
        public string? Authorization { get; set; } = null;
    }
}
