namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Who answered a proposal, from where and why.
    /// </summary>
    public sealed class ProposalAnswer
    {
        /// <summary>
        /// The person whose answer it is, or null when Armada closed the proposal.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The manager that took the request on, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The client the person signed in with, or null when it is not known.
        /// </summary>
        public CredentialClientEnum? Client { get; set; } = null;

        /// <summary>
        /// The token that answered for its owner, or null when the person answered.
        /// </summary>
        public string? CredentialId { get; set; } = null;

        /// <summary>
        /// Why, in the person's words, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The standing approval that gave the answer in the name of UserId, or null.
        /// </summary>
        public string? StandingApprovalId { get; set; } = null;
    }
}
