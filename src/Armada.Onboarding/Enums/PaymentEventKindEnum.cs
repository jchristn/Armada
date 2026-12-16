namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Normalized payment provider event kinds the service acts on.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PaymentEventKindEnum
    {
        /// <summary>
        /// A subscription was created or changed.
        /// </summary>
        SubscriptionUpdated,

        /// <summary>
        /// A subscription ended.
        /// </summary>
        SubscriptionDeleted,

        /// <summary>
        /// An invoice was created, finalized, paid or failed.
        /// </summary>
        InvoiceUpdated,

        /// <summary>
        /// An event the service does not act on.
        /// </summary>
        Ignored
    }
}
