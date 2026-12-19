namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada deps show.
    /// </summary>
    public class DepsShowSettings : OutputSettings
    {
        /// <summary>
        /// Fleet, by name or id.
        /// </summary>
        [Description("Fleet name or ID")]
        [CommandArgument(0, "<fleet>")]
        public string Fleet { get; set; } = "";

        /// <summary>
        /// Whether the manifests are read again first.
        /// </summary>
        [Description("Read the manifests of the fleet's vessels again first")]
        [CommandOption("--scan")]
        public bool Scan { get; set; } = false;
    }
}
