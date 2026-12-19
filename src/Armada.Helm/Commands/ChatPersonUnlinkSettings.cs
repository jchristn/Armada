namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for unlinking a chat account.
    /// </summary>
    public class ChatPersonUnlinkSettings : OutputSettings
    {
        /// <summary>
        /// Linked account: its ID (chp_ prefix) or its name in the chat
        /// </summary>
        [Description("Linked account: its ID (chp_ prefix) or its name in the chat")]
        [CommandArgument(0, "<ACCOUNT>")]
        public string Account { get; set; } = "";

        /// <summary>
        /// Do not ask (required without a terminal, and with --json)
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
