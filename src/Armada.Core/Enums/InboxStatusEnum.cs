namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Which items an enumeration of the inbox returns.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxStatusEnum
    {
        /// <summary>
        /// What waits for the caller, without what they put aside. The default.
        /// </summary>
        Waiting,

        /// <summary>
        /// What the caller put aside and did not come back yet.
        /// </summary>
        Snoozed
    }
}
