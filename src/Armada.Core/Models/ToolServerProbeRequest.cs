namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a probe of a tool server needs (AG-6.10): the server and the values of its secret references, resolved by the
    /// Admiral for this probe only and never stored or logged.
    /// </summary>
    public class ToolServerProbeRequest
    {
        /// <summary>
        /// The server.
        /// </summary>
        public ToolServer Server { get; set; } = new ToolServer();

        /// <summary>
        /// Environment variables of a stdio server, by name.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "The resolved references of one tool server")]
        public Dictionary<string, string> Environment { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Headers of an HTTP server, by name.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "The resolved references of one tool server")]
        public Dictionary<string, string> Headers { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Tenant whose outbound policy applies.
        /// </summary>
        public string TenantId { get; set; } = "";
    }
}
