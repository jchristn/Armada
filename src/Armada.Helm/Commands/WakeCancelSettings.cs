namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for cancelling a one-time wake.
    /// </summary>
    public class WakeCancelSettings : BaseSettings
    {
        /// <summary>
        /// Wake id.
        /// </summary>
        [Description("The one-time wake (wak_...)")]
        [CommandArgument(0, "<wake>")]
        public string Id { get; set; } = "";

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
