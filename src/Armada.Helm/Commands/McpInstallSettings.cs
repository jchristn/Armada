namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for MCP install command.
    /// </summary>
    public class McpInstallSettings : OutputSettings
    {
        /// <summary>
        /// Only show the configuration, don't write it.
        /// </summary>
        [Description("Only display the configuration, don't write it")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;

        /// <summary>
        /// Apply changes without interactive confirmation prompts.
        /// </summary>
        [Description("Apply changes without confirmation prompts")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;

        /// <summary>
        /// MCP endpoint of a remote Admiral. Default for a remote target: the target's scheme and host on port 7891 at /mcp.
        /// </summary>
        [Description("MCP endpoint of a remote Admiral (default for a remote target: its host on port 7891, path /mcp)")]
        [CommandOption("--mcp-url <URL>")]
        public string? McpUrl { get; set; }
    }
}
