namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// How a task sent to a remote employee ended.
    /// </summary>
    public class RemoteRunResult
    {
        /// <summary>
        /// Completed, Failed, Canceled or Rejected, or InputRequired or AuthRequired when the agent stopped to ask.
        /// </summary>
        public AgentTaskStateEnum State { get; set; } = AgentTaskStateEnum.Failed;

        /// <summary>
        /// The text it returned, wrapped as untrusted content.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// The text it returned as it came, for checking and for a contract. Never shown to a model unwrapped.
        /// </summary>
        public string? RawText { get; set; } = null;

        /// <summary>
        /// The first data part it returned, as JSON, or null.
        /// </summary>
        public string? DataJson { get; set; } = null;

        /// <summary>
        /// Its id of the task.
        /// </summary>
        public string? RemoteTaskId { get; set; } = null;

        /// <summary>
        /// Its id of the context.
        /// </summary>
        public string? RemoteContextId { get; set; } = null;

        /// <summary>
        /// Why it failed, when it did.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Whether the failure was reaching it (a connection, a timeout, a refused address), which recovery may retry.
        /// </summary>
        public bool Unreachable { get; set; } = false;
    }
}
