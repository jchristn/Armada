namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada report list</c>.
    /// </summary>
    public class ReportListSettings : OutputSettings
    {
        /// <summary>
        /// Filed by this employee.
        /// </summary>
        [Description("Only reports this employee (emp_ prefix) filed")]
        [CommandOption("--employee")]
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Filed in the team below this employee.
        /// </summary>
        [Description("Only reports filed by this employee or anyone below it")]
        [CommandOption("--below")]
        public string? Below { get; set; } = null;

        /// <summary>
        /// Kind.
        /// </summary>
        [Description("Only this kind: Status, Incident, Decision, Handoff or Brief")]
        [CommandOption("--kind")]
        public string? Kind { get; set; } = null;

        /// <summary>
        /// Health.
        /// </summary>
        [Description("Only this health: Healthy, AtRisk, Unhealthy or Unknown")]
        [CommandOption("--health")]
        public string? Health { get; set; } = null;

        /// <summary>
        /// Page size.
        /// </summary>
        [Description("Reports to show, 1 to 1000 (default 25)")]
        [CommandOption("--max")]
        public int Max { get; set; } = 25;
    }
}
