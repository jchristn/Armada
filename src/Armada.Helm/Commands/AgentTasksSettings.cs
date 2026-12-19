namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada a2a tasks</c>.
    /// </summary>
    public class AgentTasksSettings : BaseSettings
    {
        /// <summary>
        /// Task to show, or null to list.
        /// </summary>
        [Description("Task ID (tsk_...) to show with its history; leave out to list")]
        [CommandArgument(0, "[task]")]
        public string? Id { get; set; }

        /// <summary>
        /// State to list.
        /// </summary>
        [Description("Submitted, Working, InputRequired, AuthRequired, Completed, Failed, Canceled or Rejected (default: all)")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }

        /// <summary>
        /// Employee that gave or got the tasks.
        /// </summary>
        [Description("Employee (name or ID) that assigned or was assigned the tasks")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; }
    }
}
