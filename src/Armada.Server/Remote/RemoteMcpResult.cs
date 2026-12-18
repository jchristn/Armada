namespace Armada.Server.Remote
{
    using System.Collections.Generic;

    /// <summary>
    /// An MCP tool result, as far as a remote employee's answer is read.
    /// </summary>
    internal sealed class RemoteMcpResult
    {
        /// <summary>
        /// Content blocks.
        /// </summary>
        public List<RemoteMcpContent> Content { get; set; } = new List<RemoteMcpContent>();

        /// <summary>
        /// Structured content, passed on as JSON.
        /// </summary>
        public object? StructuredContent { get; set; } = null;

        /// <summary>
        /// Whether the tool failed.
        /// </summary>
        public bool? IsError { get; set; } = null;
    }
}
