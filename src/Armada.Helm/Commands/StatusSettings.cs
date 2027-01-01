namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Settings for status command.
    /// </summary>
    public class StatusSettings : OutputSettings
    {
        /// <summary>
        /// Show status for all vessels, not just the current directory.
        /// </summary>
        [Description("Show status for all vessels")]
        [CommandOption("--all|-a")]
        public bool All { get; set; } = false;

        /// <summary>
        /// List the open work instead of the dashboard.
        /// </summary>
        [Description("List the open work: each unfinished mission with its state, place, reason and next step. Only this list takes --max-results and --skip")]
        [CommandOption("--work")]
        public bool Work { get; set; } = false;

        /// <summary>
        /// Missions that <c>--work</c> lists.
        /// </summary>
        [Description("With --work: records to return, 1 to 1000 (default: 100)")]
        [CommandOption("--max-results <COUNT>")]
        public int? MaxResults { get; set; }

        /// <summary>
        /// Missions that <c>--work</c> skips.
        /// </summary>
        [Description("With --work: records to skip")]
        [CommandOption("--skip <COUNT>")]
        public int? Skip { get; set; }

        /// <summary>
        /// Refuse a page size or skip out of range, and paging without a list.
        /// </summary>
        /// <returns>The validation result.</returns>
        public override ValidationResult Validate()
        {
            if (!Work && (MaxResults.HasValue || Skip.HasValue)) return ValidationResult.Error("--max-results and --skip need --work.");
            if (MaxResults < 1 || MaxResults > 1000) return ValidationResult.Error("--max-results must be 1 to 1000.");
            if (Skip < 0) return ValidationResult.Error("--skip must be 0 or more.");
            return base.Validate();
        }
    }
}
