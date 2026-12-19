namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada insights time-zone</c>.
    /// </summary>
    public class InsightsTimeZoneSettings : OutputSettings
    {
        /// <summary>
        /// IANA name, or UTC.
        /// </summary>
        [Description("IANA name such as America/Los_Angeles, or UTC")]
        [CommandArgument(0, "<time-zone>")]
        public string TimeZone { get; set; } = "";
    }
}
