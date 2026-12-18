namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for MCP stdio command.
    /// </summary>
    public class McpStdioSettings : TargetSettings
    {
        /// <summary>
        /// MCP endpoint of the Admiral. Default: this machine's Admiral from settings.json, or a remote target's host on port 7891 at /mcp.
        /// </summary>
        [Description("MCP endpoint of the Admiral (default: the Admiral's host and MCP port, path /mcp)")]
        [CommandOption("--mcp-url <URL>")]
        public string? McpUrl { get; set; }
    }
}
