namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Armada.Core.Enums;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada finding dispose</c>.
    /// </summary>
    public class FindingDisposeSettings : FindingIdSettings
    {
        /// <summary>
        /// The answer.
        /// </summary>
        [Description("Fixed, Rejected, Deferred or Duplicate")]
        [CommandArgument(1, "<disposition>")]
        public FindingDispositionEnum Disposition { get; set; }

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why. Required unless it is fixed")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Commit.
        /// </summary>
        [Description("The commit that fixes it")]
        [CommandOption("--commit <HASH>")]
        public string? Commit { get; set; }

        /// <summary>
        /// Objective.
        /// </summary>
        [Description("For Deferred: the objective that holds it (obj_...). Left out, one is created")]
        [CommandOption("--objective <ID>")]
        public string? Objective { get; set; }

        /// <summary>
        /// The other finding.
        /// </summary>
        [Description("For Duplicate: the finding that says the same (fnd_...)")]
        [CommandOption("--duplicate-of <ID>")]
        public string? DuplicateOf { get; set; }
    }
}
