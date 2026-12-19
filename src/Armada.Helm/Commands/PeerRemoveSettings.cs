namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the a2a peer remove command.
    /// </summary>
    public class PeerRemoveSettings : OutputSettings
    {
        /// <summary>
        /// Peer id.
        /// </summary>
        [Description("Peer ID (apr_ prefix)")]
        [CommandArgument(0, "<peer>")]
        public string Peer { get; set; } = string.Empty;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
