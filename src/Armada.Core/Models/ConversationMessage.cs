namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// One message in a conversation. Kind and role are typed; ContentText and ThinkingText are unmanaged text
    /// (model output). Sequence is assigned by the database, per conversation, monotonically increasing.
    /// </summary>
    public class ConversationMessage
    {
        #region Public-Members

        /// <summary>
        /// Client-side flag for an optimistic message a client shows before the server has persisted it. Never
        /// serialized and never set by the server; clients use it instead of inspecting the id.
        /// </summary>
        [JsonIgnore]
        public bool IsLocal { get; set; } = false;

        /// <summary>
        /// Unique identifier (amg_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Tenant that owns the record.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Person who wrote it, for a message with the role User; the person who started the conversation for every other one.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Name of the person who wrote it, in a conversation that other people write in too. Null for every other message
        /// (computed on read; not persisted).
        /// </summary>
        public string? UserName { get; set; } = null;

        /// <summary>
        /// Conversation (ath_ prefix) the message belongs to.
        /// </summary>
        public string ConversationId
        {
            get => _ThreadId;
            set => _ThreadId = value ?? String.Empty;
        }

        /// <summary>
        /// Per-conversation sequence number, assigned on create (1-based, strictly increasing).
        /// </summary>
        public int Sequence { get; set; } = 0;

        /// <summary>
        /// Author role.
        /// </summary>
        public ConversationMessageRoleEnum Role { get; set; } = ConversationMessageRoleEnum.User;

        /// <summary>
        /// Whether a run of an employee wrote a message with the role User, and no person did. It is stored, and not sent to
        /// clients.
        /// </summary>
        [JsonIgnore]
        public bool FromRun { get; set; } = false;

        /// <summary>
        /// Message kind.
        /// </summary>
        public ConversationMessageKindEnum Kind { get; set; } = ConversationMessageKindEnum.Text;

        /// <summary>
        /// Message text (markdown). Never null.
        /// </summary>
        public string ContentText
        {
            get => _ContentText;
            set => _ContentText = value ?? String.Empty;
        }

        /// <summary>
        /// Captain reasoning shown in a collapsible section, or null.
        /// </summary>
        public string? ThinkingText { get; set; } = null;

        /// <summary>
        /// Linked action proposal (aap_ prefix) for ActionProposal and ActionResult messages, or null.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// Linked tracked work (atw_ prefix) for WorkUpdate and ActionResult messages, or null.
        /// </summary>
        public string? TrackedWorkId { get; set; } = null;

        /// <summary>
        /// Captain that wrote the message, or null.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Turn duration in milliseconds for captain replies, or null.
        /// </summary>
        public long? DurationMs { get; set; } = null;

        /// <summary>
        /// Telemetry of the captain turn that wrote this reply (time to first token and to first text, streaming,
        /// total, tool calls and tool time, input, output, and cached tokens, cost, tokens per second), or null for
        /// user messages, cards, and replies written before the server recorded it. Persisted in nullable columns of
        /// the message (migration v82).
        /// </summary>
        public CaptainChatMetrics? Metrics { get; set; } = null;

        /// <summary>
        /// UTC creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// UTC last update time.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Number of tool calls the captain made while writing this message (populated on read; not a column). The calls
        /// are read one page at a time with POST /api/v1/conversations/{id}/tool-calls/enumerate with the messageId (MCP
        /// enumerate with entityType conversation_tool_calls).
        /// </summary>
        public int ToolCallCount { get; set; } = 0;

        /// <summary>
        /// The linked proposal (populated on read when ProposalId is set).
        /// </summary>
        public Proposal? Proposal { get; set; } = null;

        /// <summary>
        /// The linked tracked work (populated on read when TrackedWorkId is set).
        /// </summary>
        public TrackedWork? TrackedWork { get; set; } = null;

        /// <summary>
        /// The linked CLI permission request of a CliPermission card (populated on read; the request stores the message
        /// id).
        /// </summary>
        public CliPermissionRequest? CliPermissionRequest { get; set; } = null;

        /// <summary>
        /// The questions of a Question message with their state and answers (populated on read; the set stores the message id).
        /// </summary>
        public ConversationQuestionSet? QuestionSet { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.ConversationMessageIdPrefix, 24);
        private string _ThreadId = String.Empty;
        private string _ContentText = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Where a person wrote it when that was in Slack or Teams, or null. Filled when messages are read.
        /// </summary>
        public ChatMessageSource? ChatSource { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationMessage()
        {
        }

        #endregion
    }
}
