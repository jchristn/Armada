namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada finding list</c>.
    /// </summary>
    public class FindingListSettings : BaseSettings
    {
        /// <summary>
        /// State to list.
        /// </summary>
        [Description("Open, Answered, Reopened, Disputed or Closed (default: all that are not closed)")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }

        /// <summary>
        /// List closed ones too.
        /// </summary>
        [Description("List closed findings too")]
        [CommandOption("--all")]
        public bool All { get; set; }

        /// <summary>
        /// Employee that raised or must answer them.
        /// </summary>
        [Description("Employee ID that raised or must answer the findings")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Voyage.
        /// </summary>
        [Description("Voyage ID (vyg_...)")]
        [CommandOption("--voyage <ID>")]
        public string? Voyage { get; set; }

        /// <summary>
        /// Mission.
        /// </summary>
        [Description("Mission ID (msn_...) that raised, made or answered them")]
        [CommandOption("--mission <ID>")]
        public string? Mission { get; set; }
    }
}
