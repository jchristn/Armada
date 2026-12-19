namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada escalation answer</c>.
    /// </summary>
    public class EscalationAnswerSettings : OutputSettings
    {
        /// <summary>
        /// The escalation.
        /// </summary>
        [Description("Escalation ID (esc_ prefix)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The answer in words.
        /// </summary>
        [Description("Your answer in words. Leave it out when you choose an option")]
        [CommandArgument(1, "[answer]")]
        public string? Answer { get; set; }

        /// <summary>
        /// The option.
        /// </summary>
        [Description("Number of the option you choose")]
        [CommandOption("--option <NUMBER>")]
        public int? Option { get; set; }
    }
}
