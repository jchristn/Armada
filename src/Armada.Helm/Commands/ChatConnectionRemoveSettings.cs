namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for removing a chat connection.
    /// </summary>
    public class ChatConnectionRemoveSettings : ChatConnectionIdSettings
    {
        /// <summary>
        /// Do not ask (required without a terminal, and with --json)
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
