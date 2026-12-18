namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What an amendment run changes in a plan.
    /// </summary>
    public class PlanAmendmentRequest
    {
        /// <summary>
        /// The finding the change answers (fnd_).
        /// </summary>
        public string? FindingId { get; set; } = null;

        /// <summary>
        /// What was wrong with the plan and what the change does about it.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The slices to change.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PlanSliceChange> Changes { get; set; } = new List<PlanSliceChange>();
    }
}
