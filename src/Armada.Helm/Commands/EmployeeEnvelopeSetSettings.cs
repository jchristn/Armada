namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee envelope set command. The scope is --duty and --tier, or a captain target.
    /// </summary>
    public class EmployeeEnvelopeSetSettings : CaptainTargetSettings
    {
        /// <summary>
        /// Employee ID or name.
        /// </summary>
        [Description("Employee ID or name")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Duty the envelope is for; every duty when absent.
        /// </summary>
        [Description("Duty the envelope is for, for example Build; every duty when absent")]
        [CommandOption("--duty <DUTY>")]
        public string? Duty { get; set; }

        /// <summary>
        /// Tier the envelope is for; every tier when absent.
        /// </summary>
        [Description("Tier the envelope is for: Economy, Standard or Premium; every tier when absent")]
        [CommandOption("--tier <TIER>")]
        public string? Tier { get; set; }

        /// <summary>
        /// Most files changed.
        /// </summary>
        [Description("Most files changed")]
        [CommandOption("--files <COUNT>")]
        public int? Files { get; set; }

        /// <summary>
        /// Most steps.
        /// </summary>
        [Description("Most steps")]
        [CommandOption("--steps <COUNT>")]
        public int? Steps { get; set; }

        /// <summary>
        /// Most context tokens the task needs.
        /// </summary>
        [Description("Most context tokens the task needs")]
        [CommandOption("--context <TOKENS>")]
        public int? Context { get; set; }

        /// <summary>
        /// Capability the captain must offer; repeat for more.
        /// </summary>
        [Description("Capability the captain must offer: tools or mcp; repeat for more")]
        [CommandOption("--capability <NAME>")]
        public string[]? Capability { get; set; }

        /// <summary>
        /// Take the measured limits for the duty and tier.
        /// </summary>
        [Description("Take the measured limits for the duty and tier")]
        [CommandOption("--accept-measured")]
        public bool AcceptMeasured { get; set; } = false;

        /// <summary>
        /// Clear the envelope of the scope.
        /// </summary>
        [Description("Clear the envelope of the scope")]
        [CommandOption("--clear")]
        public bool Clear { get; set; } = false;

        /// <summary>
        /// Why, kept on the record.
        /// </summary>
        [Description("Why, kept on the record")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
