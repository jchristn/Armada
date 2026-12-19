namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada escalation list</c>.
    /// </summary>
    public class EscalationListSettings : BaseSettings
    {
        /// <summary>
        /// One escalation to show with its history.
        /// </summary>
        [Description("Escalation ID (esc_ prefix): show its question, options and history")]
        [CommandArgument(0, "[id]")]
        public string? Id { get; set; }

        /// <summary>
        /// State.
        /// </summary>
        [Description("Only Open, Answered or Cancelled ones")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }
    }
}
