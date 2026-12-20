namespace Armada.Core.Services.Authority
{
    /// <summary>
    /// Payload of the events of a standing approval: turned on, revoked, and each proposal it approved.
    /// </summary>
    public sealed class StandingApprovalEventPayload
    {
        /// <summary>
        /// Standing approval (sap_).
        /// </summary>
        public string? StandingApprovalId { get; set; } = null;

        /// <summary>
        /// The person who turned it on (usr_).
        /// </summary>
        public string? GrantedByUserId { get; set; } = null;

        /// <summary>
        /// The proposal it approved (aap_), or null.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// The tool of that proposal, or null.
        /// </summary>
        public string? Tool { get; set; } = null;
    }
}
