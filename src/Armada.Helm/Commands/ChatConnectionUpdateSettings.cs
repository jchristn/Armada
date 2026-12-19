namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for changing a chat connection.
    /// </summary>
    public class ChatConnectionUpdateSettings : ChatConnectionFieldSettings
    {
        /// <summary>
        /// Connection: its name or ID (chc_ prefix)
        /// </summary>
        [Description("Connection: its name or ID (chc_ prefix)")]
        [CommandArgument(0, "<CONNECTION>")]
        public string Connection { get; set; } = "";

        /// <summary>
        /// New name
        /// </summary>
        [Description("New name")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// Whether Armada reads and posts there (true or false)
        /// </summary>
        [Description("Whether Armada reads and posts there (true or false)")]
        [CommandOption("--enabled <BOOL>")]
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// Ask for new tokens, or the new client secret, without echo
        /// </summary>
        [Description("Ask for new tokens, or the new client secret, without echo")]
        [CommandOption("--replace-credentials")]
        public bool ReplaceCredentials { get; set; } = false;
    }
}
