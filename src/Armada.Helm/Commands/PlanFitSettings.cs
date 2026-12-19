namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the plan fit command.
    /// </summary>
    public class PlanFitSettings : OutputSettings
    {
        /// <summary>
        /// Plan file: JSON, or Markdown holding one armada-plan block.
        /// </summary>
        [Description("Plan file: JSON, or Markdown holding one armada-plan block")]
        [CommandArgument(0, "<file>")]
        public string File { get; set; } = string.Empty;

        /// <summary>
        /// Vessel ID the plan is for; its worker envelope is a ceiling on every slice.
        /// </summary>
        [Description("Vessel ID the plan is for; its worker envelope is a ceiling on every slice")]
        [CommandOption("--vessel <ID>")]
        public string? Vessel { get; set; }

        /// <summary>
        /// Executive that would dispatch the plan; its ChooseCaptain scope is checked.
        /// </summary>
        [Description("Executive (ID, name or handle) that would dispatch the plan; its ChooseCaptain scope is checked")]
        [CommandOption("--executive <NAME>")]
        public string? Executive { get; set; }
    }
}
