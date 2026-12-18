namespace Armada.Server.A2A
{
    using Armada.Core.Models;

    /// <summary>
    /// The payload of a proposal.changed event, read back as a type.
    /// </summary>
    internal sealed class ProposalChange
    {
        public string? ConversationId { get; set; } = null;

        public Proposal? Proposal { get; set; } = null;
    }
}
