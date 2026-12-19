namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada budget clear</c>.
    /// </summary>
    public class BudgetClearSettings : OutputSettings
    {
        /// <summary>
        /// Budget ID.
        /// </summary>
        [Description("Budget ID (bdg_...)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = "";
    }
}
