namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for listing channel links.
    /// </summary>
    public class ChatLinkListSettings : BaseSettings
    {
        /// <summary>
        /// Only the channels of this connection: its name or ID
        /// </summary>
        [Description("Only the channels of this connection: its name or ID")]
        [CommandOption("--connection <CONNECTION>")]
        public string? Connection { get; set; } = null;

        /// <summary>
        /// Only the channels tied to this employee: its name or ID
        /// </summary>
        [Description("Only the channels tied to this employee: its name or ID")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; } = null;
    }
}
