namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for a command on one standing order: show, pause, resume, wake.
    /// </summary>
    public class OrderIdSettings : OutputSettings
    {
        /// <summary>
        /// Order id.
        /// </summary>
        [Description("Standing order ID (sor_...)")]
        [CommandArgument(0, "<order>")]
        public string Id { get; set; } = "";

        /// <summary>
        /// Why, or for a wake a note the turn reads.
        /// </summary>
        [Description("Why (pause, resume), or a note the wake turn reads (wake)")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
