namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A surface that carries error codes.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ErrorSurfaceEnum
    {
        /// <summary>
        /// A REST response body.
        /// </summary>
        Rest,

        /// <summary>
        /// An MCP tool result.
        /// </summary>
        Mcp,

        /// <summary>
        /// A WebSocket command reply.
        /// </summary>
        WebSocket,

        /// <summary>
        /// An A2A error or task.
        /// </summary>
        A2A
    }
}
