namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada freeze &lt;scope&gt;</c>.
    /// </summary>
    public class FreezeSettings : OutputSettings
    {
        /// <summary>
        /// Employee or lineage ID, for the scopes that need one.
        /// </summary>
        [Description("Employee name or ID, or lineage ID (lin_...), for the scopes employee, subtree and lineage")]
        [CommandArgument(0, "[id]")]
        public string? Id { get; set; }

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why; shown to everyone the freeze holds")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Also stop what runs now.
        /// </summary>
        [Description("Also stop the work that runs now; its missions end Cancelled, with what they did kept on their branches")]
        [CommandOption("--cancel")]
        public bool Cancel { get; set; } = false;

        /// <summary>
        /// Show what the freeze would hold and place nothing.
        /// </summary>
        [Description("Show the work it would hold and stop, and change nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("With --cancel: do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
