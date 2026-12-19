namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the inbox command.
    /// </summary>
    public class InboxSettings : OutputSettings
    {
        /// <summary>
        /// Show only critical items.
        /// </summary>
        [CommandOption("--critical")]
        [Description("Show only critical items")]
        public bool CriticalOnly { get; set; } = false;

        /// <summary>
        /// Show what was snoozed instead.
        /// </summary>
        [CommandOption("--snoozed")]
        [Description("Show what you put aside with 'armada inbox snooze' instead. Bring one back with: armada inbox snooze <id> --minutes 0")]
        public bool Snoozed { get; set; } = false;
    }
}
