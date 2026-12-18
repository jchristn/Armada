namespace Armada.Tui.Ask
{
    using System;
    using System.Collections.Generic;
    using Armada.Client.Socket;
    using Armada.Core.Models;

    /// <summary>
    /// A normalized conversation socket event (the dashboard's <c>AskEvent</c>): every event carries the thread it belongs
    /// to, so it can be routed to the open conversation or to the thread list. Only the fields of its
    /// <see cref="Type"/> are set.
    /// </summary>
    public class AskEvent
    {
        #region Public-Members

        /// <summary>
        /// Messages that wait for the next answer, for employee.inbox.changed.
        /// </summary>
        public List<string> QueuedMessageIds { get; set; } = new List<string>();

        /// <summary>
        /// Why the turn cannot start yet, for employee.inbox.changed; or null.
        /// </summary>
        public string? WaitDetail { get; set; } = null;

        /// <summary>
        /// Event type (<c>conversation.chunk</c>, <c>conversation.thinking</c>, <c>conversation.tool</c>, <c>turn.changed</c>, <c>conversation.message</c>,
        /// <c>proposal.changed</c>, <c>conversation.work</c>, <c>conversation.changed</c>).
        /// </summary>
        public string Type { get; set; } = "";

        /// <summary>
        /// Thread id.
        /// </summary>
        public string ConversationId { get; set; } = "";

        /// <summary>
        /// Turn id (chunk, thinking, tool, turn).
        /// </summary>
        public string TurnId { get; set; } = "";

        /// <summary>
        /// Text delta (chunk, thinking).
        /// </summary>
        public string Delta { get; set; } = "";

        /// <summary>
        /// Tool phase, or null.
        /// </summary>
        public ToolCallPhaseEnum? ToolPhase { get; set; } = null;

        /// <summary>
        /// Tool call id.
        /// </summary>
        public string? ToolId { get; set; } = null;

        /// <summary>
        /// Tool name.
        /// </summary>
        public string? ToolName { get; set; } = null;

        /// <summary>
        /// Tool arguments text.
        /// </summary>
        public string? ToolArguments { get; set; } = null;

        /// <summary>
        /// Tool result text.
        /// </summary>
        public string? ToolResult { get; set; } = null;

        /// <summary>
        /// Tool success flag.
        /// </summary>
        public bool? ToolOk { get; set; } = null;

        /// <summary>
        /// Tool elapsed milliseconds.
        /// </summary>
        public double? ToolElapsedMs { get; set; } = null;

        /// <summary>
        /// True when the CLI refused the tool call for lack of permission (CLI tool permission policy), or null.
        /// </summary>
        public bool? ToolPermissionDenied { get; set; } = null;

        /// <summary>
        /// Turn state.
        /// </summary>
        public TurnPhaseEnum State { get; set; } = TurnPhaseEnum.Started;

        /// <summary>
        /// Persisted message id of a finished turn, or null.
        /// </summary>
        public string? MessageId { get; set; } = null;

        /// <summary>
        /// Turn failure reason, or null.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Message (conversation.message).
        /// </summary>
        public ConversationMessage? Message { get; set; } = null;

        /// <summary>
        /// Proposal (proposal.changed).
        /// </summary>
        public Proposal? Proposal { get; set; } = null;

        /// <summary>
        /// Tracked work id (conversation.work).
        /// </summary>
        public string TrackedWorkId { get; set; } = "";

        /// <summary>
        /// Snapshot (conversation.work), or null.
        /// </summary>
        public TrackedWorkSnapshot? Snapshot { get; set; } = null;

        /// <summary>
        /// Tracked work row (conversation.work), or null.
        /// </summary>
        public TrackedWork? TrackedWork { get; set; } = null;

        /// <summary>
        /// Thread (conversation.changed).
        /// </summary>
        public Conversation? Thread { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AskEvent()
        {
        }

        #endregion
    }
}
