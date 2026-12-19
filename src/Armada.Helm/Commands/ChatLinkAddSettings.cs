namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for linking a channel.
    /// </summary>
    public class ChatLinkAddSettings : ChatLinkFieldSettings
    {
        /// <summary>
        /// Connection: its name or ID (chc_ prefix)
        /// </summary>
        [Description("Connection: its name or ID (chc_ prefix)")]
        [CommandArgument(0, "<CONNECTION>")]
        public string Connection { get; set; } = "";

        /// <summary>
        /// The channel's link as the chat copies it, its ID, the name of a Slack channel, or 'direct' for direct messages to the app
        /// </summary>
        [Description("The channel's link as the chat copies it, its ID, the name of a Slack channel in quotes (\"#builds\"), or 'direct' for direct messages to the app")]
        [CommandArgument(1, "<CHANNEL>")]
        public string Channel { get; set; } = "";

        /// <summary>
        /// What it is for: Office (talk to an executive), TeamFeed, Lineage or NeedsYou
        /// </summary>
        [Description("What it is for: Office (talk to an executive), TeamFeed, Lineage or NeedsYou")]
        [CommandOption("--kind <KIND>")]
        public string? Kind { get; set; } = null;
    }
}
