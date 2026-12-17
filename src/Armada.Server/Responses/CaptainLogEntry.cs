namespace Armada.Server.Responses
{
    /// <summary>
    /// One formatted line of a captain log.
    /// </summary>
    public class CaptainLogEntry
    {
        /// <summary>
        /// Readable text.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// True when the line is a tool call.
        /// </summary>
        public bool IsToolCall { get; set; } = false;

        /// <summary>
        /// The tool, when the line is a tool call.
        /// </summary>
        public string? ToolName { get; set; } = null;

        /// <summary>
        /// True when a secret-shaped value was removed.
        /// </summary>
        public bool Redacted { get; set; } = false;

        /// <summary>
        /// True when the line was shortened.
        /// </summary>
        public bool Truncated { get; set; } = false;
    }
}
