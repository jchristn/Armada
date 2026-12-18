namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// The result of <c>tools/list</c>.
    /// </summary>
    public sealed class McpToolListResult
    {
        /// <summary>
        /// Tools; only their names are read.
        /// </summary>
        public List<McpRemoteTool> Tools { get; set; } = new List<McpRemoteTool>();

        /// <summary>
        /// Cursor of the next page, or null on the last.
        /// </summary>
        public string? NextCursor { get; set; } = null;
    }
}
