namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The public surface a removed name belonged to (<see cref="Armada.Core.ApiSurface.RetiredSurface"/>).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RetiredSurfaceKindEnum
    {
        /// <summary>
        /// A REST route, named "METHOD template".
        /// </summary>
        Route,

        /// <summary>
        /// An MCP tool.
        /// </summary>
        Tool,

        /// <summary>
        /// A WebSocket command action.
        /// </summary>
        WebSocketCommand,

        /// <summary>
        /// An armada CLI command, or one of its parameters, named "command path" or "command path --option".
        /// </summary>
        CliCommand,

        /// <summary>
        /// A WebSocket event type.
        /// </summary>
        Event,

        /// <summary>
        /// A field: an MCP argument ("tool.argument"), an event payload field ("event.type:field"), or a request or
        /// response property ("Type.Property").
        /// </summary>
        Field,

        /// <summary>
        /// A settings.json key, as a camelCase dotted path.
        /// </summary>
        Setting,

        /// <summary>
        /// A public member of Armada.Client, named "Type.Member".
        /// </summary>
        SdkMember
    }
}
