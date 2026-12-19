namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for listing secret uses.
    /// </summary>
    public class SecretUsesSettings : OutputSettings
    {
        /// <summary>
        /// Only this secret (sec_ prefix)
        /// </summary>
        [Description("Only this secret (sec_ prefix)")]
        [CommandOption("--secret")]
        public string? Secret { get; set; }

        /// <summary>
        /// Only this grant (sgr_ prefix)
        /// </summary>
        [Description("Only this grant (sgr_ prefix)")]
        [CommandOption("--grant")]
        public string? Grant { get; set; }

        /// <summary>
        /// Only this run: a mission or check run id
        /// </summary>
        [Description("Only this run: a mission or check run id")]
        [CommandOption("--run")]
        public string? Run { get; set; }
    }
}
