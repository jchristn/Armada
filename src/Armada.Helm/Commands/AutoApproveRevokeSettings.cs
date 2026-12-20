namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada auto-approve revoke</c>.
    /// </summary>
    public class AutoApproveRevokeSettings : OutputSettings
    {
        /// <summary>
        /// The standing approval.
        /// </summary>
        [Description("Standing approval (sap_ prefix), as armada auto-approve list shows it")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
