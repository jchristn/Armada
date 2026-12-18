namespace Armada.Core.Models
{
    /// <summary>
    /// What a person adds to the approval or the denial of a proposal.
    /// </summary>
    public sealed class ProposalAnswerRequest
    {
        /// <summary>
        /// Why, for the executive to read, or null.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
