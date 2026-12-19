namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings that name a channel link.
    /// </summary>
    public class ChatLinkIdSettings : OutputSettings
    {
        /// <summary>
        /// Link: its ID (chl_ prefix) or the name of its channel
        /// </summary>
        [Description("Link: its ID (chl_ prefix) or the name of its channel")]
        [CommandArgument(0, "<LINK>")]
        public string Link { get; set; } = "";
    }
}
