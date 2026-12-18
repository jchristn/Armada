namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada consult list</c>.
    /// </summary>
    public class ConsultListSettings : BaseSettings
    {
        /// <summary>
        /// Queued, Running, Answered, Unanswered, Failed or Cancelled (default: all).
        /// </summary>
        [Description("Queued, Running, Answered, Unanswered, Failed or Cancelled (default: all)")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }

        /// <summary>
        /// Employee ID that asked or answered.
        /// </summary>
        [Description("Employee ID that asked or answered")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; }
    }
}
