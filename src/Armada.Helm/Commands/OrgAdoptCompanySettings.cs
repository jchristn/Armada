namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada org adopt-company</c>.
    /// </summary>
    public class OrgAdoptCompanySettings : OutputSettings
    {
        /// <summary>
        /// Say what would change and change nothing.
        /// </summary>
        [Description("Print what would change and change nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why; recorded on every revision it writes")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
