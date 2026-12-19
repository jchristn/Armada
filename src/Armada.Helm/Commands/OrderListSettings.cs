namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for listing standing orders.
    /// </summary>
    public class OrderListSettings : BaseSettings
    {
        /// <summary>
        /// State filter.
        /// </summary>
        [Description("Draft, Active, Paused or Frozen (default: all)")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }

        /// <summary>
        /// Employee filter.
        /// </summary>
        [Description("Only the orders of this employee (ID)")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; }
    }
}
