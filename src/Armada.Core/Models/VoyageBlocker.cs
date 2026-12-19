namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One reason a voyage is not finished (R17-6.1): the stage it applies to, since when, an estimate when one is
    /// computable, a sentence, and the suggested actions.
    /// </summary>
    public sealed class VoyageBlocker
    {
        /// <summary>Most actions a blocker suggests (5).</summary>
        public const int MaxActions = 5;

        /// <summary>Why the stage holds the voyage.</summary>
        public VoyageBlockerReasonEnum Reason { get; set; } = VoyageBlockerReasonEnum.Unknown;

        /// <summary>The stage (mission) it applies to; null for a voyage-wide blocker.</summary>
        public string? MissionId { get; set; } = null;

        /// <summary>The stage's title.</summary>
        public string? MissionTitle { get; set; } = null;

        /// <summary>The stage's employee, for example Worker.</summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>The stage's status.</summary>
        public MissionStatusEnum? MissionStatus { get; set; } = null;

        /// <summary>The finer reason behind it, when one exists: the assignment blocker reason (for example NoIdleCaptain) or the merge entry status.</summary>
        public string? DetailCode { get; set; } = null;

        /// <summary>The captain involved, when one is.</summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>Since when the stage has been held for this reason (best known start).</summary>
        public DateTime SinceUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When it is expected to clear, when that is computable (a backoff, a quota reset, a review deadline); otherwise null.</summary>
        public DateTime? EstimatedClearUtc { get; set; } = null;

        /// <summary>One sentence in English, for example "Stage "Write tests" is waiting for a captain: every captain is busy."</summary>
        public string Summary { get; set; } = "";

        /// <summary>Catalog key of Summary, so a client can word it in its own language, or null.</summary>
        public string? SummaryKey { get; set; } = null;

        /// <summary>Values of the placeholders of SummaryKey, or null when it has none.</summary>
        [CollectionBound(8, Reason = "The placeholders of one sentence")]
        public Dictionary<string, string>? SummaryParams { get; set; } = null;

        /// <summary>Suggested actions, most useful first.</summary>
        [CollectionBound(MaxActions, Reason = "At most MaxActions actions per blocker")]
        public List<VoyageBlockerAction> Actions { get; set; } = new List<VoyageBlockerAction>();
    }
}
