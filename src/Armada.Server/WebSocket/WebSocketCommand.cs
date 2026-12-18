namespace Armada.Server.WebSocket
{
    using System.Collections.Generic;
    using System.Text.Json.Nodes;

    /// <summary>
    /// A client message on the command route. docs/WEBSOCKET_API.md describes how its fields fill the route of the command.
    /// </summary>
    public class WebSocketCommand
    {
        /// <summary>
        /// Command name.
        /// </summary>
        public string? Action { get; set; } = null;

        /// <summary>
        /// Value the client chooses; the reply repeats it.
        /// </summary>
        public string? RequestId { get; set; } = null;

        /// <summary>
        /// First parameter of the path: an id, or a name where the route takes one.
        /// </summary>
        public string? Id { get; set; } = null;

        /// <summary>
        /// Elevation of the socket's session, for a command that needs one. Sent as the X-Armada-Elevation header of the
        /// command's request, never in its body, and never stored.
        /// </summary>
        public string? Elevation { get; set; } = null;

        /// <summary>
        /// Parameters of the path by name.
        /// </summary>
        public Dictionary<string, string>? Path { get; set; } = null;

        /// <summary>
        /// Query string of the route, or the body of a list route.
        /// </summary>
        public JsonObject? Query { get; set; } = null;

        /// <summary>
        /// Body of the route.
        /// </summary>
        public JsonNode? Data { get; set; } = null;

        /// <summary>
        /// Entity type of enumerate.
        /// </summary>
        public string? EntityType { get; set; } = null;

        /// <summary>
        /// Status, for the commands of 1.8.0 that take it here.
        /// </summary>
        public string? Status { get; set; } = null;

        /// <summary>
        /// Captain id, for the commands of 1.8.0 that take it here.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Number of log lines.
        /// </summary>
        public int? Lines { get; set; } = null;

        /// <summary>
        /// Log line offset.
        /// </summary>
        public int? Offset { get; set; } = null;

        /// <summary>
        /// Path of the backup to restore, on the Admiral's host.
        /// </summary>
        public string? FilePath { get; set; } = null;

        /// <summary>
        /// Path to write the backup to, on the Admiral's host.
        /// </summary>
        public string? OutputPath { get; set; } = null;
    }
}
