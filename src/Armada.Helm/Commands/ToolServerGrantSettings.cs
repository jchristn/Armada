namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for granting a tool server to an employee or taking it back.
    /// </summary>
    public class ToolServerGrantSettings : OutputSettings
    {
        /// <summary>
        /// Tool server name or id (tls_ prefix)
        /// </summary>
        [Description("Tool server name or id (tls_ prefix)")]
        [CommandArgument(0, "<SERVER>")]
        public string ToolServer { get; set; } = "";

        /// <summary>
        /// Employee name or id (emp_ prefix)
        /// </summary>
        [Description("Employee name or id (emp_ prefix)")]
        [CommandArgument(1, "<EMPLOYEE>")]
        public string Employee { get; set; } = "";
    }
}
