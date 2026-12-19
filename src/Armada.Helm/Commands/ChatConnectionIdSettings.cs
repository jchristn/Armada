namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings that name a chat connection.
    /// </summary>
    public class ChatConnectionIdSettings : OutputSettings
    {
        /// <summary>
        /// Connection: its name or ID (chc_ prefix)
        /// </summary>
        [Description("Connection: its name or ID (chc_ prefix)")]
        [CommandArgument(0, "<CONNECTION>")]
        public string Connection { get; set; } = "";
    }
}
