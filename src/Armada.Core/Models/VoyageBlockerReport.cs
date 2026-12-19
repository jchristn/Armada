namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Why a voyage is not finished (R17-6.2): every blocker, the one holding the voyage longest first, computed from
    /// current state. Empty for a finished voyage.
    /// </summary>
    public sealed class VoyageBlockerReport
    {
        /// <summary>Most blockers listed (256); <see cref="BlockerCount"/> carries the full count.</summary>
        public const int MaxListed = CollectionLimits.MaxConfigItems;

        /// <summary>Voyage identifier.</summary>
        public string VoyageId { get; set; } = "";

        /// <summary>Voyage status.</summary>
        public VoyageStatusEnum VoyageStatus { get; set; } = VoyageStatusEnum.Open;

        /// <summary>True when the voyage is Complete, Failed or Cancelled; it then has no blockers.</summary>
        public bool Finished { get; set; } = false;

        /// <summary>The main blocker's sentence, or what the voyage is doing when nothing blocks it.</summary>
        public string Summary { get; set; } = "";

        /// <summary>Catalog key of Summary, so a client can word it in its own language, or null.</summary>
        public string? SummaryKey { get; set; } = null;

        /// <summary>Values of the placeholders of SummaryKey, or null when it has none.</summary>
        [CollectionBound(8, Reason = "The placeholders of one sentence")]
        public Dictionary<string, string>? SummaryParams { get; set; } = null;

        /// <summary>The main blocker's reason (the first blocker), or null when there is none.</summary>
        public VoyageBlockerReasonEnum? MainReason { get; set; } = null;

        /// <summary>Stages running now (Assigned, InProgress, Testing, Verifying) that are not blocked.</summary>
        public int RunningMissions { get; set; } = 0;

        /// <summary>Blockers, the one holding the voyage longest first.</summary>
        [CollectionBound(MaxListed, Reason = "One entry per unfinished stage, at most 256; BlockerCount carries the full count")]
        public List<VoyageBlocker> Blockers { get; set; } = new List<VoyageBlocker>();

        /// <summary>Total blockers, including any beyond <see cref="MaxListed"/>.</summary>
        public int BlockerCount { get; set; } = 0;

        /// <summary>When the report was computed.</summary>
        public DateTime ComputedUtc { get; set; } = DateTime.UtcNow;
    }
}
