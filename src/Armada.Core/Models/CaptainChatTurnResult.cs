namespace Armada.Core.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// Outcome of a headless captain turn: the reply (or error) plus the tool calls observed while it ran.
    /// </summary>
    public class CaptainChatTurnResult
    {
        #region Public-Members

        /// <summary>
        /// Reply, reasoning, model, metrics, or error.
        /// </summary>
        public CaptainChatResponse Response
        {
            get => _Response;
            set => _Response = value ?? new CaptainChatResponse();
        }

        /// <summary>
        /// Tool calls observed during the turn, merged by call id (MessageId, ConversationId, and TenantId are left for the
        /// caller to fill in).
        /// </summary>
        public List<ConversationToolCall> ToolCalls
        {
            get => _ToolCalls;
            set => _ToolCalls = value ?? new List<ConversationToolCall>();
        }

        /// <summary>
        /// True when the turn asked to continue a harness session and the captain could not (its runtime cannot, or it runs on
        /// a Harbor), so nothing was launched and the caller runs the turn fresh (AG-5.13).
        /// </summary>
        public bool SessionUnavailable { get; set; } = false;

        /// <summary>
        /// True when the turn ran past its deadline. It may have made tool calls (a dispatch among them) before it was
        /// stopped, so it is never run again as a fresh session.
        /// </summary>
        public bool TimedOut { get; set; } = false;

        #endregion

        #region Private-Members

        private CaptainChatResponse _Response = new CaptainChatResponse();
        private List<ConversationToolCall> _ToolCalls = new List<ConversationToolCall>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CaptainChatTurnResult()
        {
        }

        #endregion
    }
}
