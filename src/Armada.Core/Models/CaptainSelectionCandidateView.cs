namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>Authorized selection explanation without internal account keys or peer mission identities.</summary>
    public sealed class CaptainSelectionCandidateView
    {
        /// <summary>Visible captain identity.</summary>
        public string CaptainId { get; set; } = String.Empty;
        /// <summary>Whether the caller can currently open the captain. False for deleted or no-longer-visible captains.</summary>
        public bool CaptainAvailable { get; set; }
        /// <summary>Visible captain display name.</summary>
        public string CaptainName { get; set; } = String.Empty;
        /// <summary>Configured intended model; null is unknown, never the actual reported model.</summary>
        public string? Model { get; set; }
        /// <summary>Candidate's recorded or proposed band.</summary>
        public UsageSelectionBandEnum Band { get; set; }
        /// <summary>Stable localizable explanation code.</summary>
        public string ReasonCode { get; set; } = String.Empty;
        /// <summary>Whether the usage policy permits this qualified candidate.</summary>
        public bool CanSelect { get; set; }
        /// <summary>Tightest effective headroom, separately labeled from observed provider utilization.</summary>
        public double? AvailablePercent { get; set; }
        /// <summary>Reported reset/retry hint; not a guaranteed start time.</summary>
        public DateTime? NextReconsiderUtc { get; set; }
        /// <summary>Observation time used by this decision, if known.</summary>
        public DateTime? CapturedUtc { get; set; }
        /// <summary>Position in the deterministic full comparison.</summary>
        public int Rank { get; set; }
        /// <summary>True when legacy routing currently chooses this captain.</summary>
        public bool ActualSelection { get; set; }
        /// <summary>True when the configured hypothetical usage strategy chooses this captain.</summary>
        public bool HypotheticalSelection { get; set; }
        /// <summary>Runtime login of the candidate captain; null for a host default login.</summary>
        public string? LoginId { get; set; }
        /// <summary>Why this candidate was not chosen (for example LessRemainingAllowance), or null for the chosen one.</summary>
        public string? LossReasonCode { get; set; }
        /// <summary>
        /// Missions the captain was running when this was evaluated (R17-1.4; optional, absent from a 1.6.0 Admiral). With
        /// <see cref="MaxConcurrency"/> it explains an AtCapacity reason, for example 4 of 4.
        /// </summary>
        public int? ActiveMissionCount { get; set; }
        /// <summary>The captain's mission slot limit when this was evaluated (R17-1.4; optional).</summary>
        public int? MaxConcurrency { get; set; }

        /// <summary>
        /// Observed stage duration p50 in milliseconds for the mission's employee (R17-5.17), or null when the captain has
        /// too few completed stages of it.
        /// </summary>
        public long? StageP50Ms { get; set; }
    }
}
