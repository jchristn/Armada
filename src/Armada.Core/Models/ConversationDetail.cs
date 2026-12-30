namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A conversation with counts of what it holds. The collections are read one page at a time: tracked work with POST
    /// /api/v1/conversations/{id}/work/enumerate, proposals with POST /api/v1/conversations/{id}/proposals/enumerate, CLI
    /// permission requests with POST /api/v1/cli-permissions/requests/enumerate (conversationId), and the running turn's tool
    /// calls with POST /api/v1/conversations/{id}/tool-calls/enumerate with the turnId (MCP enumerate with the same names
    /// as entityType).
    /// </summary>
    public class ConversationDetail
    {
        #region Public-Members

        /// <summary>
        /// The conversation.
        /// </summary>
        public Conversation Conversation
        {
            get => _Conversation;
            set => _Conversation = value ?? new Conversation();
        }

        /// <summary>
        /// Number of work items the conversation tracks (every state). Conversation.ActiveWorkCount counts the active ones.
        /// </summary>
        public long TrackedWorkCount { get; set; } = 0;

        /// <summary>
        /// Number of proposals still waiting for a decision.
        /// </summary>
        public long PendingProposalCount { get; set; } = 0;

        /// <summary>
        /// Number of pending CLI permission requests of the conversation's captain.
        /// </summary>
        public long PendingCliPermissionCount { get; set; } = 0;

        /// <summary>
        /// The questions that wait for a person in the conversation, or null.
        /// </summary>
        public ConversationQuestionSet? OpenQuestions { get; set; } = null;

        /// <summary>
        /// What the captain turn running in the conversation has produced so far (streamed text, thinking, and the number of
        /// tool calls), or null when no turn is running. Lets a client that opens the conversation mid-turn restore the live
        /// reply; the tool calls themselves are paged.
        /// </summary>
        public ConversationTurnProgress? ActiveTurn { get; set; } = null;

        /// <summary>
        /// Messages that arrived while a turn was under way and wait for the next one, oldest first. The next turn reads them
        /// together.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<QueuedMessage> Queue
        {
            get => _Queue;
            set => _Queue = value ?? new List<QueuedMessage>();
        }

        #endregion

        #region Private-Members

        private Conversation _Conversation = new Conversation();
        private List<QueuedMessage> _Queue = new List<QueuedMessage>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationDetail()
        {
        }

        #endregion
    }
}
