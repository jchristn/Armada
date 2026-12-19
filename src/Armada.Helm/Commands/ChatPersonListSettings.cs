namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for listing linked chat accounts.
    /// </summary>
    public class ChatPersonListSettings : BaseSettings
    {
        /// <summary>
        /// Only the accounts of this connection: its name or ID
        /// </summary>
        [Description("Only the accounts of this connection: its name or ID")]
        [CommandOption("--connection <CONNECTION>")]
        public string? Connection { get; set; } = null;
    }
}
