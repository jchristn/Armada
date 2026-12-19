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
    }
}
