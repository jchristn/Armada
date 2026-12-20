namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada auto-approve on</c>.
    /// </summary>
    public class AutoApproveOnSettings : OutputSettings
    {
        /// <summary>
        /// One employee.
        /// </summary>
        [Description("Approve the requests of this employee (name or emp_ id)")]
        [CommandOption("--employee")]
        public string? Employee { get; set; } = null;

        /// <summary>
        /// An employee and its team.
        /// </summary>
        [Description("Approve the requests of this employee and everyone below it (name or emp_ id)")]
        [CommandOption("--team")]
        public string? Team { get; set; } = null;

        /// <summary>
        /// Every employee of the tenant.
        /// </summary>
        [Description("Approve the requests of every employee of this tenant")]
        [CommandOption("--everyone")]
        public bool Everyone { get; set; } = false;

        /// <summary>
        /// Storing commands.
        /// </summary>
        [Description("Store commands that Armada runs later on your hosts (workflow profiles, vessels, fleet actions, tool servers, registries, merge entries)")]
        [CommandOption("--store-commands")]
        public bool StoreCommands { get; set; } = false;

        /// <summary>
        /// Checks with a command.
        /// </summary>
        [Description("Run checks with a command of their own")]
        [CommandOption("--check-commands")]
        public bool CheckCommands { get; set; } = false;

        /// <summary>
        /// Fleet actions that run a command.
        /// </summary>
        [Description("Run fleet actions that run a command")]
        [CommandOption("--fleet-action-commands")]
        public bool FleetActionCommands { get; set; } = false;

        /// <summary>
        /// Why.
        /// </summary>
        [Description("A note on why, kept with it")]
        [CommandOption("--reason")]
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
