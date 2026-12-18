namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a tool server's tools can do, as a person assigns it (AG-6.10). A shadow run is given only ReadOnly servers.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ToolServerEffectClassEnum
    {
        /// <summary>
        /// Its tools only read.
        /// </summary>
        ReadOnly,

        /// <summary>
        /// Its tools change something inside the organization, such as a ticket or a table.
        /// </summary>
        Writes,

        /// <summary>
        /// Its tools reach people or systems outside the organization, such as a post or a sent message.
        /// </summary>
        Outward
    }
}
