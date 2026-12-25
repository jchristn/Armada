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

        /// <summary>
        /// The ArgumentsBasis of the proposal as the person read it, or null. When the proposal asks for something else by now,
        /// the approval is refused with the code ProposalChanged and nothing runs. Every Armada client sends it.
        /// </summary>
        public string? ArgumentsBasis { get; set; } = null;
    }
}
