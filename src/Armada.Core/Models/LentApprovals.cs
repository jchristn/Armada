namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The approvals a token may give for its owner.
    /// </summary>
    public class LentApprovals
    {
        /// <summary>
        /// Credential id (crd_). Read only.
        /// </summary>
        public string CredentialId { get; set; } = "";

        /// <summary>
        /// The lent kinds. Sending the list replaces the whole of it, and an empty list takes every kind back.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<LentApproval> Approvals { get; set; } = new List<LentApproval>();
    }
}
