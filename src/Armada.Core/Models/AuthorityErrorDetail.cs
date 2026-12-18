namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Data of a refusal that the authority rules gave: the code, the reason, what is missing and who can approve it.
    /// </summary>
    public class AuthorityErrorDetail
    {
        /// <summary>
        /// Refusal code: AuthorityRequired, PersonOnly or ElevationRequired.
        /// </summary>
        public string Code { get; set; } = "";

        /// <summary>
        /// The exact reason.
        /// </summary>
        public AuthorityReasonEnum Reason { get; set; } = AuthorityReasonEnum.Undeclared;

        /// <summary>
        /// What was asked for.
        /// </summary>
        public string Act { get; set; } = "";

        /// <summary>
        /// Authority kind that is missing, or null.
        /// </summary>
        public AuthorityKindEnum? MissingKind { get; set; } = null;

        /// <summary>
        /// Scope the missing authority would need.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScope> MissingScopes { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Who can approve the act, nearest first.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<AuthorityApprover> Approvers { get; set; } = new List<AuthorityApprover>();

        /// <summary>
        /// The detail of a decision.
        /// </summary>
        /// <param name="decision">Decision that does not allow the act.</param>
        /// <returns>The detail.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the decision is null.</exception>
        public static AuthorityErrorDetail From(AuthorityDecision decision)
        {
            if (decision == null) throw new ArgumentNullException(nameof(decision));
            return new AuthorityErrorDetail
            {
                Code = decision.Code ?? "",
                Reason = decision.Reason,
                Act = decision.Act,
                MissingKind = decision.MissingKind,
                MissingScopes = decision.MissingScopes,
                Approvers = decision.Approvers
            };
        }
    }
}
