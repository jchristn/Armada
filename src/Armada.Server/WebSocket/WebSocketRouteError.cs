namespace Armada.Server.WebSocket
{
    using System.Text.Json.Nodes;

    /// <summary>
    /// The parts of a REST error reply that a command error carries on.
    /// </summary>
    internal sealed class WebSocketRouteError
    {
        /// <summary>
        /// Category of the error.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Message for a person.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// Standard text of the category.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Details, with the code of the refusal in <c>code</c>.
        /// </summary>
        public JsonNode? Data { get; set; } = null;
    }
}
