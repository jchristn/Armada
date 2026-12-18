namespace Armada.Client.Socket
{
    using System;

    /// <summary>
    /// Payload of proposal.changed: a proposal was created or changed.
    /// </summary>
    public class ProposalEvent
    {
        #region Public-Members

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The proposal.
        /// </summary>
        public Armada.Core.Models.Proposal? Proposal { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ProposalEvent()
        {
        }

        #endregion
    }
}
