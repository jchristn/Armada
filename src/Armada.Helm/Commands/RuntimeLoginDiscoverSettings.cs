namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada runtime-login discover</c>.
    /// </summary>
    public class RuntimeLoginDiscoverSettings : OutputSettings
    {
        /// <summary>
        /// Harbor to look on; omit for the Admiral host.
        /// </summary>
        [Description("Harbor ID to look on (default: the Admiral host)")]
        [CommandOption("--harbor <HARBOR>")]
        public string? Harbor { get; set; }
    }
}
