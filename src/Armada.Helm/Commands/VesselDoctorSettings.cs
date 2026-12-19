namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada vessel doctor</c>.
    /// </summary>
    public class VesselDoctorSettings : VesselRecordsSettings
    {
        /// <summary>
        /// Window in days.
        /// </summary>
        [Description("How many days back to look (default 30)")]
        [CommandOption("--window-days <DAYS>")]
        public int? WindowDays { get; set; }
    }
}
