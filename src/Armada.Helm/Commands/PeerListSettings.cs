namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the a2a peer list command.
    /// </summary>
    public class PeerListSettings : BaseSettings
    {
        /// <summary>
        /// State filter.
        /// </summary>
        [Description("Only peers in this state: Active, Suspended or Removed")]
        [CommandOption("--state <STATE>")]
        public string? State { get; set; }
    }
}
