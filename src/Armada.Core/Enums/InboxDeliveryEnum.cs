namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an inbox item reaches a person who set nothing.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxDeliveryEnum
    {
        /// <summary>
        /// Sent to the person's devices, and listed.
        /// </summary>
        Push,

        /// <summary>
        /// Listed only.
        /// </summary>
        List
    }
}
