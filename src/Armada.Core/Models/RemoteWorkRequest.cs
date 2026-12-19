namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A stage, an assignment or a consult to send to a remote employee as one task.
    /// </summary>
    public class RemoteWorkRequest
    {
        /// <summary>
        /// The text of the work.
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// The duty it is done under, or null for a question.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Armada's task id, sent as metadata so a reply can be matched.
        /// </summary>
        public string? TaskId { get; set; } = null;

        /// <summary>
        /// Armada's lineage, sent as the context so a task the agent sends back attaches to it.
        /// </summary>
        public string? ContextId { get; set; } = null;

        /// <summary>
        /// The hop the agent's own work would be, sent as metadata.
        /// </summary>
        public int Hop { get; set; } = 1;

        /// <summary>
        /// How long to wait for the end, in seconds.
        /// </summary>
        public int TimeoutSeconds { get; set; } = 600;
    }
}
