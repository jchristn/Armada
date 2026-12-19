namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a wake ended. The employee reports the first five; the server records the other two.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WakeOutcomeEnum
    {
        /// <summary>
        /// Nothing to do. The interval doubles, up to the order's maximum.
        /// </summary>
        Quiet,

        /// <summary>
        /// The employee did something. The interval stays where it is.
        /// </summary>
        Acted,

        /// <summary>
        /// A person is needed. The order is held until the item it raised is answered.
        /// </summary>
        Attention,

        /// <summary>
        /// The employee escalated. The order is held until the item it raised is answered.
        /// </summary>
        Escalated,

        /// <summary>
        /// The employee said it failed, or the run crashed. The interval backs off; three in a row pause the order.
        /// </summary>
        Failed,

        /// <summary>
        /// A freeze or a guard stopped the wake before it started.
        /// </summary>
        Skipped,

        /// <summary>
        /// The turn ended without an outcome. The interval stays; three in a row pause the order.
        /// </summary>
        Unreported
    }
}
