namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a person reads before answering an inbox item.
    /// </summary>
    public sealed class InboxItemDetail
    {
        /// <summary>
        /// Id of the item.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Kind of the item.
        /// </summary>
        public string Kind { get; set; } = "";

        /// <summary>
        /// The answers it takes now.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The options of one kind")]
        public List<InboxOption> Options { get; set; } = new List<InboxOption>();

        /// <summary>
        /// The proposal with who may approve it and the authority that would allow it from now on, or null for another kind.
        /// </summary>
        public Proposal? Proposal { get; set; } = null;

        /// <summary>
        /// The question with its context and options, for an escalation.
        /// </summary>
        public Escalation? Escalation { get; set; } = null;

        /// <summary>
        /// The questions of a conversation, for a question item. They are answered in their conversation.
        /// </summary>
        public ConversationQuestionSet? QuestionSet { get; set; } = null;

        /// <summary>
        /// Both positions, for a dispute.
        /// </summary>
        public Dispute? Dispute { get; set; } = null;

        /// <summary>
        /// Who answered it, for an item that no longer waits but can still be read, such as a proposal.
        /// </summary>
        public AlreadyAnsweredDetail? Answered { get; set; } = null;

        /// <summary>
        /// Name of the peer whose task waits for this answer, or null when no peer does.
        /// </summary>
        public string? WaitingPeerName { get; set; } = null;
    }
}
