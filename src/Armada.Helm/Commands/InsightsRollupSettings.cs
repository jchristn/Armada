namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada insights rollup</c>.
    /// </summary>
    public class InsightsRollupSettings : OutputSettings
    {
        /// <summary>
        /// First day, yyyy-MM-dd, in the tenant time zone.
        /// </summary>
        [Description("First day, yyyy-MM-dd, in the tenant time zone")]
        [CommandOption("--from <DAY>")]
        public string? From { get; set; }

        /// <summary>
        /// Last day (default the first).
        /// </summary>
        [Description("Last day (default the first)")]
        [CommandOption("--to <DAY>")]
        public string? To { get; set; }
    }
}
