namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the remote add command.
    /// </summary>
    public class RemoteAddSettings : OutputSettings
    {
        /// <summary>
        /// Endpoint.
        /// </summary>
        [Description("The agent's base URL (A2A) or MCP endpoint")]
        [CommandArgument(0, "<endpoint>")]
        public string Endpoint { get; set; } = string.Empty;

        /// <summary>
        /// Protocol.
        /// </summary>
        [Description("A2A (default) or Mcp")]
        [CommandOption("--protocol <PROTOCOL>")]
        public string? Protocol { get; set; }

        /// <summary>
        /// Name.
        /// </summary>
        [Description("Name; defaults to the name on the agent's card")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; }

        /// <summary>
        /// MCP tool.
        /// </summary>
        [Description("For MCP: the tool that takes the work")]
        [CommandOption("--mcp-tool <TOOL>")]
        public string? McpTool { get; set; }

        /// <summary>
        /// Credential secret.
        /// </summary>
        [Description("Secret in the vault sent to the agent as its bearer token")]
        [CommandOption("--credential-secret <SECRET>")]
        public string? CredentialSecret { get; set; }

        /// <summary>
        /// Duties.
        /// </summary>
        [Description("A duty, such as Judge or Specify; repeat for more")]
        [CommandOption("--duty <DUTY>")]
        public string[]? Duties { get; set; }

        /// <summary>
        /// Manager.
        /// </summary>
        [Description("Manager, by ID or name")]
        [CommandOption("--manager <EMPLOYEE>")]
        public string? Manager { get; set; }
    }
}
