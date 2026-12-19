namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A finding was raised, rejected or reopened again after its dispute was decided (code DisputeDecided).
    /// </summary>
    public sealed class DisputeDecidedException : OrganizationRefusedException
    {
        /// <summary>
        /// Refusal code.
        /// </summary>
        public const string ErrorCode = "DisputeDecided";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="dispute">The decided dispute.</param>
        /// <exception cref="ArgumentNullException">Thrown when dispute is null.</exception>
        public DisputeDecidedException(Dispute dispute)
            : base(ErrorCode, "Finding " + (dispute ?? throw new ArgumentNullException(nameof(dispute))).Id + " was already decided: " + dispute.Decision + ". " + dispute.DecisionReason + " The decision binds both sides; follow it.")
        {
        }
    }
}
