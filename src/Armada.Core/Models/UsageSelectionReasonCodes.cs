namespace Armada.Core.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// Stable semantic selection reason codes. Codes are persisted in the ledger and used as translation keys by
    /// every client, so values must never be renamed. Clients localize display text; Armada never stores it.
    /// </summary>
    public static class UsageSelectionReasonCodes
    {
        /// <summary>A captain was selected with sufficient headroom.</summary>
        public const string SelectedForHeadroom = "SelectedForHeadroom";

        /// <summary>Observe admitted the captain existing routing chose; the configured strategy only recorded its own choice.</summary>
        public const string SelectedByRouting = "SelectedByRouting";

        /// <summary>An administrator's recovery permission let an eligible captain run instead of the preferred one.</summary>
        public const string AuthorizedFallback = "AuthorizedFallback";

        /// <summary>The candidate has sufficient launch headroom.</summary>
        public const string SufficientHeadroom = "SufficientHeadroom";

        /// <summary>The candidate is selectable only through an authorized soft-reserve exception.</summary>
        public const string AuthorizedReserveException = "AuthorizedReserveException";

        /// <summary>No candidate was supplied for evaluation.</summary>
        public const string NoEligibleCaptain = "NoEligibleCaptain";

        /// <summary>More candidates than MaximumCandidates; nothing is selected from a truncated set.</summary>
        public const string CandidateLimitExceeded = "CandidateLimitExceeded";

        /// <summary>
        /// The captain has no free mission slot. Recorded by Armada before 1.7.0; 1.7.0 records <see cref="AtCapacity"/>
        /// for a captain whose own slots are full. Kept so stored decisions still explain themselves.
        /// </summary>
        public const string CaptainConcurrencyLimit = "CaptainConcurrencyLimit";

        /// <summary>
        /// R17-1.4: every mission slot of the captain is in use, and routing would choose from it if one were free. The
        /// candidate carries its active and maximum count, and NextReconsiderUtc carries the expected free slot when the
        /// captain's recent stage durations allow an estimate. Distinct from <see cref="RoutingPreferenceExcluded"/>.
        /// </summary>
        public const string AtCapacity = "AtCapacity";

        /// <summary>The candidate is outside the mission's allowed routing preference buckets.</summary>
        public const string RoutingPreferenceExcluded = "RoutingPreferenceExcluded";

        /// <summary>An authoritative quota hold or a proven exhausted window blocks the account.</summary>
        public const string AccountQuotaExhausted = "AccountQuotaExhausted";

        /// <summary>A classified provider cooldown blocks the account.</summary>
        public const string AccountCooldown = "AccountCooldown";

        /// <summary>Headroom is below the protected reserve plus the per-attempt reservation.</summary>
        public const string BelowReserve = "BelowReserve";

        /// <summary>The captain's account identity is not verified.</summary>
        public const string UsageIdentityUnknown = "UsageIdentityUnknown";

        /// <summary>
        /// Usage capture is off server-wide (UsageCapture.Enabled false) and the captain has no runtime login whose refresh
        /// would read its usage, so lowest usage cannot rank it (UT-04).
        /// </summary>
        public const string UsageCaptureDisabled = "UsageCaptureDisabled";

        /// <summary>The capture configuration changed since the latest evidence.</summary>
        public const string UsageConfigurationChanged = "UsageConfigurationChanged";

        /// <summary>No usage observation exists for the account.</summary>
        public const string UsageMissing = "UsageMissing";

        /// <summary>The observation is timestamped too far in the future.</summary>
        public const string FutureObservation = "FutureObservation";

        /// <summary>The latest observation is older than the effective freshness horizon.</summary>
        public const string UsageStale = "UsageStale";

        /// <summary>The latest observation failed, was derived or has an unsupported source.</summary>
        public const string UsageNotAuthoritative = "UsageNotAuthoritative";

        /// <summary>Unsettled debt aged past MaximumUnsettledSeconds.</summary>
        public const string UsageUncertainDebt = "UsageUncertainDebt";

        /// <summary>No applicable window could be evaluated.</summary>
        public const string NoApplicableWindows = "NoApplicableWindows";

        /// <summary>A window or estimate was malformed, non-finite or negative.</summary>
        public const string UsageEvidenceInvalid = "UsageEvidenceInvalid";

        /// <summary>A model-scoped window exists but the captain's model is unknown.</summary>
        public const string UsageModelUnknown = "UsageModelUnknown";

        /// <summary>A window has a scope that is not proven to apply.</summary>
        public const string UsageScopeUnknown = "UsageScopeUnknown";

        /// <summary>A window reset passed or its identity is unconfirmed; a fresh capture is required.</summary>
        public const string AwaitingFreshUsage = "AwaitingFreshUsage";

        /// <summary>The decision ledger could not be written; no process is started.</summary>
        public const string SelectionPersistenceUnavailable = "SelectionPersistenceUnavailable";

        /// <summary>The chosen captain is waiting on dock or host placement.</summary>
        public const string PlacementWaiting = "PlacementWaiting";

        /// <summary>The mission is not pending.</summary>
        public const string MissionNotPending = "MissionNotPending";

        /// <summary>The mission has no tenant scope.</summary>
        public const string MissionScopeUnavailable = "MissionScopeUnavailable";

        /// <summary>A launch retry backoff is pending.</summary>
        public const string LaunchRetryPending = "LaunchRetryPending";

        /// <summary>The mission's voyage is complete, cancelled or failed.</summary>
        public const string VoyageNotRunnable = "VoyageNotRunnable";

        /// <summary>The mission's vessel no longer exists.</summary>
        public const string VesselMissing = "VesselMissing";

        /// <summary>The vessel shares its local and working directory.</summary>
        public const string VesselMisconfigured = "VesselMisconfigured";

        /// <summary>A preferred captain cannot run and fallback needs an administrator's recovery permission.</summary>
        public const string FallbackPermissionRequired = "FallbackPermissionRequired";

        /// <summary>The captain is not bound to the runtime login the target names.</summary>
        public const string LoginMismatch = "LoginMismatch";

        /// <summary>The captain is not the captain, or not of the runtime and model, the target names.</summary>
        public const string TargetMismatch = "TargetMismatch";

        /// <summary>The captain's runtime login is signed out, expired, unreachable or inactive.</summary>
        public const string LoginSignedOut = "LoginSignedOut";

        /// <summary>The captain's runtime login already runs its maximum number of concurrent missions.</summary>
        public const string LoginConcurrencyLimit = "LoginConcurrencyLimit";

        /// <summary>
        /// The captain's runtime login is inactive (drained): it takes no new missions until it is reactivated, while the
        /// missions already running on it finish.
        /// </summary>
        public const string LoginInactive = "LoginInactive";

        /// <summary>
        /// The captain's runtime login lives on a connected Harbor that does not advertise the <c>runtime-logins</c>
        /// capability; update the Harbor to run the captain.
        /// </summary>
        public const string HarborLacksRuntimeLogins = "HarborLacksRuntimeLogins";

        /// <summary>The captain is not among those that the employee that asked for the work may use.</summary>
        public const string NotInAllowedSet = "NotInAllowedSet";

        /// <summary>The captain's runtime login is cooling down after a provider limit.</summary>
        public const string LoginCooldown = "LoginCooldown";

        /// <summary>The candidate's login authenticates with an API key: it has no plan windows and is selectable under an explicit strategy.</summary>
        public const string ApiKeyLogin = "ApiKeyLogin";

        /// <summary>A selectable candidate lost because another login has more remaining allowance.</summary>
        public const string LessRemainingAllowance = "LessRemainingAllowance";

        /// <summary>A selectable candidate lost because another login has less remaining allowance (MostUsedAllowance drains one login first).</summary>
        public const string MoreRemainingAllowance = "MoreRemainingAllowance";

        /// <summary>A selectable candidate lost because its usage is unknown and logins with known headroom rank first.</summary>
        public const string UnknownUsageRankedLast = "UnknownUsageRankedLast";

        /// <summary>A selectable candidate lost because it is an API-key login and subscription logins with known headroom rank first.</summary>
        public const string ApiKeyRankedAfterSubscription = "ApiKeyRankedAfterSubscription";

        /// <summary>A selectable candidate lost because its API key spent more tokens in the API-key window.</summary>
        public const string MoreApiKeySpend = "MoreApiKeySpend";

        /// <summary>A selectable candidate lost because it is in a lower routing preference bucket.</summary>
        public const string LowerRoutingPreference = "LowerRoutingPreference";

        /// <summary>A selectable candidate lost on a tie break: login load, outcome score, last assignment or id order.</summary>
        public const string TieBreak = "TieBreak";

        /// <summary>
        /// A selectable candidate lost to a captain with a lower observed stage duration for the employee: on a tie, or under
        /// the Fastest strategy (R17-5.18).
        /// </summary>
        public const string SlowerStageDuration = "SlowerStageDuration";

        /// <summary>
        /// Waiting reasons that do not clear on their own and need an operator: account identity, capture configuration
        /// or capture failures, the candidate limit, and a needed fallback permission. Reserve, quota, cooldown and capacity
        /// waits are excluded because time or running work resolves them.
        /// </summary>
        public static IReadOnlyList<string> OperatorActionable { get; } = new List<string>
        {
            UsageIdentityUnknown, UsageCaptureDisabled, UsageConfigurationChanged, UsageMissing, UsageStale, UsageNotAuthoritative,
            UsageEvidenceInvalid, UsageModelUnknown, UsageScopeUnknown, CandidateLimitExceeded, FallbackPermissionRequired,
            "UsageHostMismatch", "UsageHostUnresolved"
        }.AsReadOnly();
    }
}
