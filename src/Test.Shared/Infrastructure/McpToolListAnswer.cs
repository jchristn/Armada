namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// A JSON-RPC answer to <c>tools/list</c>.
    /// </summary>
    public sealed class McpToolListAnswer
    {
        /// <summary>
        /// Result, or null for an error.
        /// </summary>
        public McpToolListResult? Result { get; set; } = null;
    }
}
