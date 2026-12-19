namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for settling what a release left for a person.
    /// </summary>
    public class ReleaseSettleSettings : OutputSettings
    {
        /// <summary>
        /// Propagation ID (pgn_ prefix)
        /// </summary>
        [Description("Propagation ID (pgn_ prefix)")]
        [CommandArgument(0, "<PROPAGATION>")]
        public string Propagation { get; set; } = "";
    }
}
