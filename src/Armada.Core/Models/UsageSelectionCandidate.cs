namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>Read-only evaluator input assembled after shared eligibility and routing fences.</summary>
    public sealed class UsageSelectionCandidate
    {
        /// <summary>Captain identifier, used as an ordinal final tie-breaker.</summary>
        public string CaptainId { get; set; } = String.Empty;

        /// <summary>Normalized provider used only for comparable-window tie breaking.</summary>
        public string? Provider { get; set; } = null;

        /// <summary>Proven intended model, or null when automatic routing is unresolved.</summary>
        public string? Model { get; set; } = null;

        /// <summary>Existing deterministic routing order inside a preference bucket, supplied by shared routing.</summary>
        public int FirstAvailableRank { get; set; } = 0;

        /// <summary>Existing routing preference bucket; lower is preferred.</summary>
        public int RoutingBucket { get; set; } = 0;

        /// <summary>Existing safety/capacity/eligibility blocker, or null.</summary>
        public string? IneligibilityReason { get; set; } = null;

        /// <summary>Occupied execution slots at evaluation.</summary>
        public int OccupiedSlots { get; set; } = 0;

        /// <summary>Effective positive captain capacity.</summary>
        public int Capacity { get; set; } = 1;

        /// <summary>When an at-capacity captain is expected to have a free slot (R17-1.4), or null when unknown.</summary>
        public DateTime? ExpectedFreeUtc { get; set; } = null;

        /// <summary>
        /// Observed stage duration p50 in milliseconds for the mission's employee, or null when the captain has too few
        /// completed stages of it (R17-5.17). Breaks a tie inside a comparable group and explains a loss to a faster captain.
        /// </summary>
        public long? StageP50Ms { get; set; } = null;

        /// <summary>Known assignment timestamp; unknown never wins by being zero.</summary>
        public DateTime? LastAssignedUtc { get; set; } = null;

        /// <summary>Whether current effective account membership is verified.</summary>
        public bool IdentityVerified { get; set; } = false;

        /// <summary>
        /// Whether the server-wide usage capture switch is off and nothing else reads this captain's usage (it has no
        /// runtime login, whose refresh would). Such a candidate is Unknown with reason UsageCaptureDisabled (UT-04).
        /// </summary>
        public bool UsageCaptureOff { get; set; } = false;

        /// <summary>Existing quota hold that unknown evidence cannot bypass.</summary>
        public bool HasAuthoritativeQuotaHold { get; set; } = false;

        /// <summary>Classified provider cooldown, if present.</summary>
        public DateTime? CooldownUntilUtc { get; set; } = null;

        /// <summary>Observation timestamp, not completion time of a failed retry.</summary>
        public DateTime? CapturedUtc { get; set; } = null;

        /// <summary>Status of the selected evidence.</summary>
        public UsageSnapshotStatusEnum Status { get; set; } = UsageSnapshotStatusEnum.Failed;

        /// <summary>Evidence source; derived estimates cannot authorize usage.</summary>
        public UsageCaptureSourceEnum Source { get; set; } = UsageCaptureSourceEnum.Derived;

        /// <summary>Capture interval for the existing freshness policy.</summary>
        public int EffectiveCaptureIntervalSeconds { get; set; } = 60;

        /// <summary>Whether evidence belongs to the effective account configuration.</summary>
        public bool ConfigurationMatches { get; set; } = true;

        /// <summary>Whether aged consumption estimates make the account uncertain.</summary>
        public bool HasUncertainDebt { get; set; } = false;

        /// <summary>
        /// Login identity captains are grouped by for per-login ranking (the runtime login, else the usage account, else
        /// the captain), or null to treat the captain as its own login.
        /// </summary>
        public string? LoginKey { get; set; } = null;

        /// <summary>Runtime login identifier (rlg_ prefix) of the captain, or null for a host default login.</summary>
        public string? LoginId { get; set; } = null;

        /// <summary>Whether the captain's login authenticates with an API key (no plan windows).</summary>
        public bool IsApiKeyLogin { get; set; } = false;

        /// <summary>Tokens the captain's API key spent over the API-key window, or null when unknown.</summary>
        public long? ApiKeyTokensInWindow { get; set; } = null;

        /// <summary>Applicable-window inputs; null list entries are invalid evidence.</summary>
        public List<UsageSelectionWindowEvidence> Windows { get; set; } = new List<UsageSelectionWindowEvidence>();
    }
}
