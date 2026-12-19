namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for listing secret grants.
    /// </summary>
    public class SecretGrantsSettings : OutputSettings
    {
        /// <summary>
        /// Show the grants that were taken back too
        /// </summary>
        [Description("Show the grants that were taken back too")]
        [CommandOption("--all")]
        public bool All { get; set; }
    }
}
