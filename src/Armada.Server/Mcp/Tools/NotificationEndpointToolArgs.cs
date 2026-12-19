namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the notification endpoint tools: the endpoint's id, and what is written.
    /// </summary>
    internal sealed class NotificationEndpointToolArgs : NotificationEndpointRequest
    {
        /// <summary>
        /// Endpoint (nep_ prefix).
        /// </summary>
        public string? EndpointId { get; set; } = null;
    }
}
