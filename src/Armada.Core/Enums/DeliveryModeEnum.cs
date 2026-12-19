namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a Needs You item reaches a person.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DeliveryModeEnum
    {
        /// <summary>
        /// A push to the person's devices now, and the item in Needs You.
        /// </summary>
        PushNow,

        /// <summary>
        /// No push; the item waits in Needs You and is counted in the next brief.
        /// </summary>
        HeldForBrief,

        /// <summary>
        /// No push; the item is only in Needs You.
        /// </summary>
        InAppOnly
    }
}
