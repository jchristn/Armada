namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada employee inbox</c>.
    /// </summary>
    public class EmployeeInboxSettings : OutputSettings
    {
        /// <summary>
        /// Employee id or name.
        /// </summary>
        [Description("Employee ID or name")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Items in this state.
        /// </summary>
        [Description("Only items in this state: Pending, Delivered or Done")]
        [CommandOption("--state")]
        public string? State { get; set; } = null;

        /// <summary>
        /// Items of this kind.
        /// </summary>
        [Description("Only items of this kind, for example Escalation or Assignment")]
        [CommandOption("--kind")]
        public string? Kind { get; set; } = null;

        /// <summary>
        /// Page size.
        /// </summary>
        [Description("Items to show, 1 to 1000 (default 50)")]
        [CommandOption("--max")]
        public int Max { get; set; } = 50;
    }
}
