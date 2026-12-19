namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for playbook remove command.
    /// </summary>
    public class PlaybookRemoveSettings : OutputSettings
    {
        /// <summary>
        /// Playbook ID or file name.
        /// </summary>
        [Description("Playbook ID or file name")]
        [CommandArgument(0, "<playbook>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
