namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for listing chat posts.
    /// </summary>
    public class ChatPostListSettings : BaseSettings
    {
        /// <summary>
        /// Only the posts of this connection: its name or ID
        /// </summary>
        [Description("Only the posts of this connection: its name or ID")]
        [CommandOption("--connection <CONNECTION>")]
        public string? Connection { get; set; } = null;

        /// <summary>
        /// Waiting, Sending, Sent or Undelivered
        /// </summary>
        [Description("Waiting, Sending, Sent or Undelivered")]
        [CommandOption("--state <STATE>")]
        public string? State { get; set; } = null;
    }
}
