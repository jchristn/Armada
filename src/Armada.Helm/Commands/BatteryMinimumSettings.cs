namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the battery minimum command. Each value is a percent from 0 to 100, or <c>off</c>.
    /// </summary>
    public class BatteryMinimumSettings : OutputSettings
    {
        /// <summary>
        /// Minimum for Economy work.
        /// </summary>
        [Description("Percent of the planted defects for Economy work, 0 to 100, or off")]
        [CommandOption("--economy")]
        public string? Economy { get; set; } = null;

        /// <summary>
        /// Minimum for Standard work.
        /// </summary>
        [Description("Percent of the planted defects for Standard work, 0 to 100, or off")]
        [CommandOption("--standard")]
        public string? Standard { get; set; } = null;

        /// <summary>
        /// Minimum for Premium work.
        /// </summary>
        [Description("Percent of the planted defects for Premium work, 0 to 100, or off")]
        [CommandOption("--premium")]
        public string? Premium { get; set; } = null;
    }
}
