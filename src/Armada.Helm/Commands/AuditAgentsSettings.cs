namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada audit agents</c>.
    /// </summary>
    public class AuditAgentsSettings : BaseSettings
    {
        /// <summary>
        /// Employee that acted.
        /// </summary>
        [Description("Only acts of this employee (emp_ prefix, or its name)")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Lineage the acts belong to.
        /// </summary>
        [Description("Only acts of this lineage (lin_ prefix)")]
        [CommandOption("--lineage <ID>")]
        public string? Lineage { get; set; }

        /// <summary>
        /// Mission that acted.
        /// </summary>
        [Description("Only acts of this mission (msn_ prefix)")]
        [CommandOption("--mission <ID>")]
        public string? Mission { get; set; }

        /// <summary>
        /// Tool that was called.
        /// </summary>
        [Description("Only calls of this tool")]
        [CommandOption("--tool <NAME>")]
        public string? Tool { get; set; }

        /// <summary>
        /// What Armada decided.
        /// </summary>
        [Description("Only acts with this decision: Allowed, NeedsApproval or Refused")]
        [CommandOption("--decision <DECISION>")]
        public string? Decision { get; set; }

        /// <summary>
        /// How far back to look, in hours.
        /// </summary>
        [Description("Only acts of the last so many hours")]
        [CommandOption("--hours <HOURS>")]
        public int? Hours { get; set; }

        /// <summary>
        /// Whether reads are listed too.
        /// </summary>
        [Description("List reads too")]
        [CommandOption("--reads")]
        public bool Reads { get; set; } = false;
    }
}
