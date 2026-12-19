namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for changing a tool server.
    /// </summary>
    public class ToolServerUpdateSettings : ToolServerChangeSettings
    {
        /// <summary>
        /// Tool server name or id (tls_ prefix)
        /// </summary>
        [Description("Tool server name or id (tls_ prefix)")]
        [CommandArgument(0, "<SERVER>")]
        public string ToolServer { get; set; } = "";

        /// <summary>
        /// A new name
        /// </summary>
        [Description("A new name")]
        [CommandOption("--name <NAME>")]
        public string? NewName { get; set; } = null;
    }
}
