namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who made or changed a standing order.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StandingOrderOriginEnum
    {
        /// <summary>
        /// A person, in a client or through their harness.
        /// </summary>
        Person,

        /// <summary>
        /// The employee the order belongs to, under SetStandingOrders.
        /// </summary>
        Employee,

        /// <summary>
        /// A manager above the employee, under its Retune authority (the StandingOrder or WakeTuning class).
        /// </summary>
        Manager,

        /// <summary>
        /// The Admiral itself: a pause after three Failed or Unreported wakes, or a freeze.
        /// </summary>
        Admiral
    }
}
