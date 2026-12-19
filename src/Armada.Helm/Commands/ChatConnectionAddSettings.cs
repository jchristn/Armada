namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for connecting Slack or Teams.
    /// </summary>
    public class ChatConnectionAddSettings : ChatConnectionFieldSettings
    {
        /// <summary>
        /// Name of the connection
        /// </summary>
        [Description("Name of the connection")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Slack or Teams
        /// </summary>
        [Description("Slack or Teams")]
        [CommandOption("--provider <SERVICE>")]
        public string Provider { get; set; } = "";
    }
}
