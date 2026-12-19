namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada org revert</c>.
    /// </summary>
    public class OrgRevertSettings : OutputSettings
    {
        /// <summary>
        /// Manifest apply id.
        /// </summary>
        [Description("Manifest apply ID (mfa_ prefix), as printed by org apply")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = "";

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why; recorded on the apply and on every revision the revert writes")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
