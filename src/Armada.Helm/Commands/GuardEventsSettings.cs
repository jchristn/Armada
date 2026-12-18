namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada guard events</c>.
    /// </summary>
    public class GuardEventsSettings : BaseSettings
    {
        /// <summary>
        /// Guard, or null for all.
        /// </summary>
        [Description("Only this guard, for example PingPong")]
        [CommandOption("--guard <GUARD>")]
        public string? Guard { get; set; }

        /// <summary>
        /// Employee ID.
        /// </summary>
        [Description("Only trips about this employee (emp_...)")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Lineage ID.
        /// </summary>
        [Description("Only trips in this lineage (lin_...)")]
        [CommandOption("--lineage <LINEAGE>")]
        public string? Lineage { get; set; }
    }
}
