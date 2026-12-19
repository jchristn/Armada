namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// The days that an Insights command covers.
    /// </summary>
    public class InsightsRangeSettings : OutputSettings
    {
        /// <summary>
        /// Days or weeks up to today, such as 7d or 12w (default 7d).
        /// </summary>
        [Description("Days or weeks up to today, such as 7d or 12w (default 7d)")]
        [CommandOption("--range <RANGE>")]
        public string? Range { get; set; }

        /// <summary>
        /// First day, yyyy-MM-dd, in the tenant time zone.
        /// </summary>
        [Description("First day, yyyy-MM-dd, in the tenant time zone")]
        [CommandOption("--from <DAY>")]
        public string? From { get; set; }

        /// <summary>
        /// Last day, included (default today).
        /// </summary>
        [Description("Last day, included (default today)")]
        [CommandOption("--to <DAY>")]
        public string? To { get; set; }
    }
}
