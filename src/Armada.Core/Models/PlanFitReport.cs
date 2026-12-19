namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The fit check of a whole plan (AG-6.3): one entry per slice and the validator's findings. A plan fits when no
    /// slice is TooLarge or NoCandidate and the validator found nothing; Unknown is allowed and flagged.
    /// </summary>
    public class PlanFitReport
    {

        /// <summary>
        /// Most findings, and most contract errors, a report lists. Whether the plan fits counts them all.
        /// </summary>
        public const int MaxFindings = 500;

        /// <summary>
        /// The plan: its Plan stage mission (msn_ prefix), or null for a draft.
        /// </summary>
        public string? PlanId { get; set; } = null;

        /// <summary>
        /// The contract version of the plan.
        /// </summary>
        public int? ContractVersion { get; set; } = null;

        /// <summary>
        /// Whether the plan may be dispatched as it is.
        /// </summary>
        public bool Fits { get; set; } = true;

        /// <summary>
        /// The worst result of a slice: TooLarge, then NoCandidate, then Unknown, then Fits.
        /// </summary>
        public SliceFitResultEnum Result { get; set; } = SliceFitResultEnum.Fits;

        /// <summary>
        /// One entry per slice, in plan order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems, Reason = "One per slice of the plan, which CollectionBounds limits")]
        public List<SliceFit> Slices { get; set; } = new List<SliceFit>();

        /// <summary>
        /// What the validator and the fit check found, each naming the slice and the field.
        /// </summary>
        [CollectionBound(MaxFindings, Reason = "PlanFitService keeps the first MaxFindings")]
        public List<PlanSliceFinding> Findings { get; set; } = new List<PlanSliceFinding>();

        /// <summary>
        /// Errors of the plan contract that name no slice field (a preview only): a missing title, a bad parent key, an
        /// ownership overlap. A Plan stage's plan with such errors never reaches the fit check.
        /// </summary>
        [CollectionBound(MaxFindings, Reason = "PlanFitService keeps the first MaxFindings")]
        public List<string> ContractErrors { get; set; } = new List<string>();

        /// <summary>
        /// In plain words.
        /// </summary>
        public string Summary { get; set; } = "";
    }
}
