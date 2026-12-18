namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada a2a send</c>.
    /// </summary>
    public class A2ASendSettings : A2ASettings
    {
        /// <summary>
        /// The agent.
        /// </summary>
        [Description("The agent: its URL (any A2A agent), or an employee of the target Admiral by ID or name")]
        [CommandArgument(0, "<url-or-employee>")]
        public string Agent { get; set; } = string.Empty;

        /// <summary>
        /// The message.
        /// </summary>
        [Description("The message")]
        [CommandArgument(1, "<text>")]
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Stream the task's updates.
        /// </summary>
        [Description("Stream the task's updates as they happen")]
        [CommandOption("--stream")]
        public bool Stream { get; set; }

        /// <summary>
        /// Continue a task.
        /// </summary>
        [Description("Continue this task (an answer to input-required)")]
        [CommandOption("--task <ID>")]
        public string? TaskId { get; set; }

        /// <summary>
        /// Context to continue.
        /// </summary>
        [Description("Context of an earlier exchange, to continue the conversation")]
        [CommandOption("--context <ID>")]
        public string? ContextId { get; set; }
    }
}
