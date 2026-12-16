namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Status of a support case.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SupportCaseStatusEnum
    {
        /// <summary>
        /// New and not yet answered.
        /// </summary>
        Open,

        /// <summary>
        /// Staff answered; waiting on the customer.
        /// </summary>
        WaitingOnCustomer,

        /// <summary>
        /// The customer answered; waiting on staff.
        /// </summary>
        WaitingOnSupport,

        /// <summary>
        /// Closed.
        /// </summary>
        Closed
    }
}
