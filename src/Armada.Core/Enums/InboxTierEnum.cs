namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an inbox item stands to the work behind it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxTierEnum
    {
        /// <summary>
        /// Something waits for a person's decision.
        /// </summary>
        Decision,

        /// <summary>
        /// Work stopped and does not go on by itself.
        /// </summary>
        Problem,

        /// <summary>
        /// Advice. Nothing waits for it.
        /// </summary>
        Notice
    }
}
