namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada guard explain</c>.
    /// </summary>
    public class GuardExplainSettings : OutputSettings
    {
        /// <summary>
        /// Guard, or null for all.
        /// </summary>
        [Description("One guard, for example HopLimit (default: all)")]
        [CommandArgument(0, "[guard]")]
        public string? Guard { get; set; }

        /// <summary>
        /// Employee ID or name.
        /// </summary>
        [Description("The employee it is about (ID or name)")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Lineage ID.
        /// </summary>
        [Description("The lineage it is about (lin_...)")]
        [CommandOption("--lineage <LINEAGE>")]
        public string? Lineage { get; set; }
    }
}
