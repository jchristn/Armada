namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How a registered tool server is reached (AG-6.10, docs/TOOL_SERVERS.md).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ToolServerTransportEnum
    {
        /// <summary>
        /// A command the host starts, speaking MCP on its standard input and output.
        /// </summary>
        Stdio,

        /// <summary>
        /// A streamable HTTP address, checked by the outbound address policy.
        /// </summary>
        Http
    }
}
