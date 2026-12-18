namespace Armada.Server.Remote
{
    /// <summary>
    /// One content block of an MCP tool result, as far as a remote employee's answer is read.
    /// </summary>
    internal sealed class RemoteMcpContent
    {
        /// <summary>
        /// Block type; only text is read.
        /// </summary>
        public string? Type { get; set; } = null;

        /// <summary>
        /// Text of a text block.
        /// </summary>
        public string? Text { get; set; } = null;
    }
}
