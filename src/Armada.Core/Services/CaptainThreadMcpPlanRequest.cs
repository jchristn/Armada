namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Inputs for <see cref="CaptainLaunchIsolationPlanner"/>: which runtime is launching, where the Admiral's MCP server listens,
    /// where per-launch files may be written, the session token the connection must carry, and the parts of the host
    /// user's own client configuration the planner needs to read (never write) so it can override or disable the host's
    /// Armada entries without touching the CLI's login.
    /// </summary>
    public sealed class CaptainThreadMcpPlanRequest
    {
        #region Public-Members

        /// <summary>
        /// The captain's runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// The Admiral MCP port. Without a valid port or <see cref="McpUrl"/> the process gets no Armada server.
        /// </summary>
        public int McpPort { get; set; } = 0;

        /// <summary>
        /// The host MCP clients must use to reach the Admiral's MCP listener (see
        /// <see cref="ArmadaMcpConfigBuilder.ClientHostFor"/>). Defaults to localhost; null or empty also means localhost.
        /// </summary>
        public string McpHost
        {
            get => _McpHost;
            set => _McpHost = String.IsNullOrWhiteSpace(value) ? ArmadaMcpConfigBuilder.DefaultHost : value;
        }

        /// <summary>
        /// Absolute path to a per-launch directory the caller deletes when the process exits. Files that hold no
        /// project context (for example the Claude Code and Mux server documents) are written here.
        /// </summary>
        public string ScopedConfigDirectory
        {
            get => _ScopedConfigDirectory;
            set => _ScopedConfigDirectory = value ?? String.Empty;
        }

        /// <summary>
        /// Absolute path to the throwaway working directory of the turn. Project-local client configuration
        /// (Gemini, Cursor) is written here, so it must never be a real repository checkout.
        /// </summary>
        public string WorkingDirectory
        {
            get => _WorkingDirectory;
            set => _WorkingDirectory = value ?? String.Empty;
        }

        /// <summary>
        /// The run token the connection must carry. An empty token produces an empty plan.
        /// </summary>
        public string SessionToken
        {
            get => _SessionToken;
            set => _SessionToken = value ?? String.Empty;
        }

        /// <summary>
        /// Contents of the host user's Codex <c>config.toml</c> (read from <c>CODEX_HOME</c> or <c>~/.codex</c>), or null.
        /// Used only to find existing Armada server entries to disable for the turn.
        /// </summary>
        public string? HostCodexConfigToml { get; set; } = null;

        /// <summary>
        /// Contents of the host user's OpenCode configuration files (global <c>opencode.json</c> / <c>opencode.jsonc</c> and
        /// any <c>OPENCODE_CONFIG</c> file). Used only to find existing Armada server entries to disable for the turn.
        /// </summary>
        public List<string> HostOpenCodeConfigDocuments
        {
            get => _HostOpenCodeConfigDocuments;
            set => _HostOpenCodeConfigDocuments = value ?? new List<string>();
        }

        /// <summary>
        /// Contents of the host user's Cursor <c>~/.cursor/mcp.json</c>, or null. Used only to find existing Armada server
        /// entries, which the turn's project-local configuration then replaces under the same names.
        /// </summary>
        public string? HostCursorMcpJson { get; set; } = null;

        /// <summary>
        /// The <c>OPENCODE_CONFIG_CONTENT</c> value already present in the Admiral's environment, or null. The planner
        /// merges its own entries into it rather than replacing the user's inline configuration.
        /// </summary>
        public string? ExistingOpenCodeConfigContent { get; set; } = null;

        /// <summary>
        /// Contents of the host user's pi configuration (<c>~/.pi/agent/mcp.json</c>, or <c>$PI_CODING_AGENT_DIR/mcp.json</c>).
        /// Used only to find existing Armada server entries, which the launch's project <c>.pi/mcp.json</c> then replaces
        /// under the same names (a project entry replaces a user entry of the same name).
        /// </summary>
        public List<string> HostPiMcpConfigDocuments
        {
            get => _HostPiMcpConfigDocuments;
            set => _HostPiMcpConfigDocuments = value ?? new List<string>();
        }

        /// <summary>
        /// Contents of a <c>.pi/mcp.json</c> that already exists in the working directory (for example one the repository
        /// commits), or null. The planner keeps its servers, overrides the Armada entries, and restores the original file
        /// after the launch.
        /// </summary>
        public string? ExistingPiProjectMcpJson { get; set; } = null;

        /// <summary>
        /// Contents of a <c>.cursor/mcp.json</c> that already exists in the working directory, or null. A full-isolation
        /// launch restores it after the process exits.
        /// </summary>
        public string? ExistingCursorProjectMcpJson { get; set; } = null;

        /// <summary>
        /// The resolved config directory of the runtime login the launch runs as on this host, or null for the host default
        /// login. Runtimes read the host client configuration from it (for example the login's Codex <c>config.toml</c>), and
        /// no plan ever redirects it.
        /// </summary>
        public string? LoginConfigDirectory { get; set; } = null;

        /// <summary>
        /// Contents of the <c>config/mcp_config.json</c> in the Antigravity profile this launch runs with, or null.
        /// </summary>
        public string? HostAntigravityMcpJson { get; set; } = null;

        /// <summary>
        /// Full MCP URL when it is not <c>http://host:port/mcp</c>, for example the https address a Harbor was given; null to
        /// build it from <see cref="McpHost"/> and <see cref="McpPort"/>.
        /// </summary>
        public string? McpUrl { get; set; } = null;

        /// <summary>
        /// Tool servers granted to the run's employee that this run gets (AG-6.10), written beside Armada's own entry.
        /// </summary>
        public List<Armada.Core.Models.ToolServerLaunchEntry> ToolServers { get; set; } = new List<Armada.Core.Models.ToolServerLaunchEntry>();

        /// <summary>
        /// Whether the launch puts every tool call to Armada: no settings file of the CLI is read, so none of its rules can
        /// allow a tool (AG-8.12).
        /// </summary>
        public bool AskEveryTool { get; set; } = false;

        /// <summary>
        /// Armada's MCP URL, or null when neither a URL nor a valid port is set.
        /// </summary>
        /// <returns>The URL, or null.</returns>
        public string? ResolveMcpUrl()
        {
            if (!String.IsNullOrWhiteSpace(McpUrl)) return McpUrl.Trim();
            return McpPort > 0 && McpPort <= 65535 ? ArmadaMcpConfigBuilder.GetMcpUrl(McpPort, McpHost) : null;
        }

        #endregion

        #region Private-Members

        private string _McpHost = ArmadaMcpConfigBuilder.DefaultHost;
        private string _ScopedConfigDirectory = String.Empty;
        private string _WorkingDirectory = String.Empty;
        private string _SessionToken = String.Empty;
        private List<string> _HostOpenCodeConfigDocuments = new List<string>();
        private List<string> _HostPiMcpConfigDocuments = new List<string>();

        #endregion
    }
}
