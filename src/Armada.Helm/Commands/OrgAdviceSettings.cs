namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada org advice</c>.
    /// </summary>
    public class OrgAdviceSettings : BaseSettings
    {
        /// <summary>
        /// Employee at the top of the subtree to advise on.
        /// </summary>
        [Description("Only the subtree below this employee, by ID or name")]
        [CommandArgument(0, "[name]")]
        public string? Name { get; set; }

        /// <summary>
        /// Advice kind.
        /// </summary>
        [Description("Only this kind: Idle, AtSpanLimit, DuplicateDefinition, NoCaptain or CardLint")]
        [CommandOption("--kind <KIND>")]
        public string? Kind { get; set; }
    }
}
