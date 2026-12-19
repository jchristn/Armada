namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for a command that names one tool server.
    /// </summary>
    public class ToolServerIdSettings : OutputSettings
    {
        /// <summary>
        /// Tool server name or id (tls_ prefix)
        /// </summary>
        [Description("Tool server name or id (tls_ prefix)")]
        [CommandArgument(0, "<SERVER>")]
        public string ToolServer { get; set; } = "";
    }
}
