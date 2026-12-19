namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for changing a channel link.
    /// </summary>
    public class ChatLinkUpdateSettings : ChatLinkFieldSettings
    {
        /// <summary>
        /// Link: its ID (chl_ prefix) or the name of its channel
        /// </summary>
        [Description("Link: its ID (chl_ prefix) or the name of its channel")]
        [CommandArgument(0, "<LINK>")]
        public string Link { get; set; } = "";

        /// <summary>
        /// Whether Armada reads and posts there (true or false)
        /// </summary>
        [Description("Whether Armada reads and posts there (true or false)")]
        [CommandOption("--enabled <BOOL>")]
        public bool? Enabled { get; set; } = null;
    }
}
