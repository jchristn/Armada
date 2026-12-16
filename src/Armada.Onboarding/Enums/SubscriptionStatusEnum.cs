namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Status of a subscription.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SubscriptionStatusEnum
    {
        /// <summary>
        /// Paid up or free.
        /// </summary>
        Active,

        /// <summary>
        /// In a trial period.
        /// </summary>
        Trialing,

        /// <summary>
        /// A payment failed; the tenant stays active during the grace period.
        /// </summary>
        PastDue,

        /// <summary>
        /// Payment is still missing after the grace period; the tenant is suspended.
        /// </summary>
        Unpaid,

        /// <summary>
        /// The subscription ended.
        /// </summary>
        Canceled
    }
}
