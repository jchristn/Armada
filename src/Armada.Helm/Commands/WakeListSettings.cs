namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for listing wakes, or showing one.
    /// </summary>
    public class WakeListSettings : BaseSettings
    {
        /// <summary>
        /// Wake id, to show one.
        /// </summary>
        [Description("Wake ID (wak_...) to show; leave out to list")]
        [CommandArgument(0, "[wake]")]
        public string? Id { get; set; }

        /// <summary>
        /// Order filter.
        /// </summary>
        [Description("Only the wakes of this standing order (ID)")]
        [CommandOption("--order <ID>")]
        public string? Order { get; set; }

        /// <summary>
        /// Employee filter.
        /// </summary>
        [Description("Only the wakes of this employee (ID)")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Outcome filter.
        /// </summary>
        [Description("Quiet, Acted, Attention, Escalated, Failed, Skipped or Unreported")]
        [CommandOption("--outcome <OUTCOME>")]
        public string? Outcome { get; set; }

        /// <summary>
        /// State filter.
        /// </summary>
        [Description("Waiting (one-time wakes), Claimed, Running or Ended (default: all)")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }
    }
}
