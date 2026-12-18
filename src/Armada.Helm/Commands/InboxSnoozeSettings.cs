namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada inbox snooze</c>.
    /// </summary>
    public class InboxSnoozeSettings : OutputSettings
    {
        /// <summary>
        /// The item.
        /// </summary>
        [Description("Item ID, as armada inbox lists it")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Minutes to hide it.
        /// </summary>
        [Description("Minutes to hide it from you; 0 shows it again (default: 1440, one day)")]
        [CommandOption("--minutes <MINUTES>")]
        public int Minutes { get; set; } = 1440;
    }
}
