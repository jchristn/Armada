namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada message thread</c>.
    /// </summary>
    public class MessageThreadSettings : BaseSettings
    {
        /// <summary>
        /// Thread ID (mth_...) to show.
        /// </summary>
        [Description("Thread ID (mth_...) to show; leave out to list threads")]
        [CommandArgument(0, "[thread]")]
        public string? Id { get; set; }

        /// <summary>
        /// Open or Closed (default: all).
        /// </summary>
        [Description("Open or Closed (default: all)")]
        [CommandOption("--status <STATE>")]
        public string? Status { get; set; }

        /// <summary>
        /// Employee ID that takes part in the threads.
        /// </summary>
        [Description("Employee ID that takes part in the threads")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; }
    }
}
