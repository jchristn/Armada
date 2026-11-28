namespace Armada.Helm.Commands
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// MCP client whose configuration <c>armada mcp install</c> and <c>armada mcp remove</c> manage. Decisions use this
    /// kind, never the display name.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    internal enum McpClientKindEnum
    {
        /// <summary>
        /// Claude Code.
        /// </summary>
        ClaudeCode,

        /// <summary>
        /// Codex CLI.
        /// </summary>
        Codex,

        /// <summary>
        /// Gemini CLI.
        /// </summary>
        GeminiCli,

        /// <summary>
        /// Cursor.
        /// </summary>
        Cursor,

        /// <summary>
        /// Mux.
        /// </summary>
        Mux,

        /// <summary>
        /// OpenCode.
        /// </summary>
        OpenCode,

        /// <summary>
        /// pi (pi.dev).
        /// </summary>
        Pi,

        /// <summary>
        /// Antigravity CLI (agy).
        /// </summary>
        Antigravity
    }
}
