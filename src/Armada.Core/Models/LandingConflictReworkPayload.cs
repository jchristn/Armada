namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Payload of a <c>mission.landing_conflict_rework</c> event (R17-5.13): a plan slice's branch conflicted with its
    /// target in the merge queue, and Armada sent the slice back for a rework round instead of failing it.
    /// </summary>
    public sealed class LandingConflictReworkPayload
    {
        /// <summary>Merge queue entry that conflicted.</summary>
        public string? MergeEntryId { get; set; } = null;

        /// <summary>Branch the slice was landing on.</summary>
        public string? TargetBranch { get; set; } = null;

        /// <summary>Files git reported as conflicted.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "Conflicted files of one merge, listed for the rework Worker")]
        public List<string> ConflictedFiles { get; set; } = new List<string>();

        /// <summary>The rework Worker created for the slice.</summary>
        public string? ReworkMissionId { get; set; } = null;
    }
}
