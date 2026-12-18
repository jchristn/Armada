namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an operation is called.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PersonOnlySurfaceEnum
    {
        /// <summary>A REST route, and the WebSocket command that maps to it.</summary>
        Route,

        /// <summary>An MCP tool.</summary>
        Tool,

        /// <summary>A WebSocket command that has no route.</summary>
        Command
    }
}
