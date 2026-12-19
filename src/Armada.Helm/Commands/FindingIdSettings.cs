namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of the commands that take one finding.
    /// </summary>
    public class FindingIdSettings : OutputSettings
    {
        /// <summary>
        /// Finding ID.
        /// </summary>
        [Description("Finding ID (fnd_...)")]
        [CommandArgument(0, "<finding>")]
        public string Id { get; set; } = string.Empty;
    }
}
