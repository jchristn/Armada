namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How soon an item in an employee's inbox should be read. Urgent items are read first.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxUrgencyEnum
    {
        /// <summary>
        /// Read in the order it arrived.
        /// </summary>
        Normal,

        /// <summary>
        /// Read before every normal item.
        /// </summary>
        Urgent
    }
}
