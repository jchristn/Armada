namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A merge-queue landing conflict handed to the mission service so a plan slice can be sent back for rework instead
    /// of failing (R17-5.13).
    /// </summary>
    public sealed class LandingConflictRework
    {
        /// <summary>Merge queue entry that conflicted.</summary>
        public string? MergeEntryId { get; set; } = null;

        /// <summary>Branch the slice was landing on.</summary>
        public string? TargetBranch { get; set; } = null;

        /// <summary>Files git reported as conflicted.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "Conflicted files of one merge, listed for the rework Worker")]
        public List<string> ConflictedFiles { get; set; } = new List<string>();

        /// <summary>Set by the mission service: the rework Worker it created.</summary>
        public string? ReworkMissionId { get; set; } = null;
    }
}
