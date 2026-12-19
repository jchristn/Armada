namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// The stage time flags (1.7.0) shared by <c>captain add</c>, <c>captain update</c>, <c>employee stage-time</c> and
    /// <c>pipeline stage-time</c>. An omitted flag keeps the stored value; <c>inherit</c> clears it.
    /// </summary>
    public class StageTimeFlagSettings : OutputSettings
    {
        /// <summary>
        /// First-response timeout in seconds (1 to 1800), or inherit.
        /// </summary>
        [Description("Seconds to wait for an attempt's first output (1 to 1800), or inherit to clear")]
        [CommandOption("--first-response-timeout <SECONDS>")]
        public string? FirstResponseTimeout { get; set; }

        /// <summary>
        /// Stage budget in minutes (1 to 1440), or inherit.
        /// </summary>
        [Description("Minutes a stage may run across relaunches (1 to 1440), or inherit to clear")]
        [CommandOption("--stage-budget <MINUTES>")]
        public string? StageBudget { get; set; }

        /// <summary>
        /// Overrun action: reroute (RerouteThenTierUp), warn (WarnOnly), fail (Fail), or inherit.
        /// </summary>
        [Description("On overrun: reroute, warn or fail, or inherit to clear")]
        [CommandOption("--overrun-action <ACTION>")]
        public string? OverrunAction { get; set; }
    }
}
