namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How Armada reaches the agent behind a remote employee (AG-4.13).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RemoteProtocolEnum
    {
        /// <summary>
        /// An A2A 1.0 agent: its Agent Card is fetched from the endpoint and work is sent as tasks.
        /// </summary>
        A2A,

        /// <summary>
        /// An MCP server: work is sent as a call of one of its tools.
        /// </summary>
        Mcp
    }
}
