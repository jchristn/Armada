namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.IO;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>Shared semantic English fallback catalog for web and native selection inspection. Thread safe.</summary>
    public static class UsageSelectionText
    {
        private static readonly IReadOnlyDictionary<string, string> _Messages = Load();
        /// <summary>Every semantic key of the catalog.</summary>
        public static IEnumerable<string> Keys => _Messages.Keys;

        /// <summary>Resolve a semantic key without exposing a missing key as a fabricated explanation.</summary>
        public static string Get(string key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return _Messages.TryGetValue(key, out string? message) ? message : key;
        }

        /// <summary>Resolve the stable localizable explanation key for an admission reason.</summary>
        public static string ReasonKey(string? code) => code switch
        {
            "PlacementWaiting" => "usageSelection.reason.placement",
            "LaunchRetryPending" => "usageSelection.reason.retry",
            "VoyageNotRunnable" => "usageSelection.reason.voyage",
            "SelectedForHeadroom" => "usageSelection.reason.selected",
            "SelectedByRouting" => "usageSelection.reason.routed",
            "AuthorizedFallback" => "usageSelection.reason.fallback",
            "SufficientHeadroom" => "usageSelection.reason.headroom",
            "BelowReserve" => "usageSelection.reason.reserve",
            "AccountQuotaExhausted" => "usageSelection.reason.exhausted",
            "FallbackPermissionRequired" => "usageSelection.reason.fallbackPermission",
            "AccountCooldown" => "usageSelection.reason.cooldown",
            "UsageIdentityUnknown" => "usageSelection.reason.identity",
            "UsageCaptureDisabled" => "usageSelection.reason.captureDisabled",
            "UsageConfigurationChanged" => "usageSelection.reason.configuration",
            "UsageMissing" => "usageSelection.reason.missing",
            "FutureObservation" => "usageSelection.reason.future",
            "UsageStale" => "usageSelection.reason.stale",
            "UsageNotAuthoritative" => "usageSelection.reason.authority",
            "UsageUncertainDebt" => "usageSelection.reason.debt",
            "NoApplicableWindows" => "usageSelection.reason.windows",
            "UsageEvidenceInvalid" => "usageSelection.reason.invalid",
            "UsageModelUnknown" => "usageSelection.reason.model",
            "UsageScopeUnknown" => "usageSelection.reason.scope",
            "AwaitingFreshUsage" => "usageSelection.reason.reset",
            "NoEligibleCaptain" => "usageSelection.reason.eligible",
            "CaptainConcurrencyLimit" => "usageSelection.reason.capacity",
            "AtCapacity" => "usageSelection.reason.atCapacity",
            "CandidateLimitExceeded" => "usageSelection.reason.limit",
            "SelectionPersistenceUnavailable" => "usageSelection.reason.persistence",
            "UsageHostMismatch" => "usageSelection.reason.host",
            "UsageHostUnresolved" => "usageSelection.reason.hostUnknown",
            "MissionScopeUnavailable" => "usageSelection.reason.missionScope",
            "MissionNotPending" => "usageSelection.reason.notPending",
            "VesselMissing" => "usageSelection.reason.vessel",
            "VesselMisconfigured" => "usageSelection.reason.vesselConfiguration",
            "RequestedCaptainInactive" => "usageSelection.reason.inactive",
            "CaptainInactive" => "usageSelection.reason.inactive",
            "CaptainQuarantined" => "usageSelection.reason.quarantine",
            "ReviewAuthorExcluded" => "usageSelection.reason.review",
            "CaptainScopeMismatch" => "usageSelection.reason.ownership",
            "WorkerEnvelopeIncompatible" => "usageSelection.reason.envelope",
            "RoutingPreferenceExcluded" => "usageSelection.reason.routing",
            "AuthorizedReserveException" => "usageSelection.reason.exception",
            "LoginMismatch" => "usageSelection.reason.loginMismatch",
            "TargetMismatch" => "usageSelection.reason.targetMismatch",
            "LoginSignedOut" => "usageSelection.reason.loginSignedOut",
            "LoginInactive" => "usageSelection.reason.loginInactive",
            "LoginConcurrencyLimit" => "usageSelection.reason.loginConcurrency",
            "NotInAllowedSet" => "usageSelection.reason.allowedSet",
            "LoginCooldown" => "usageSelection.reason.loginCooldown",
            "ApiKeyLogin" => "usageSelection.reason.apiKeyLogin",
            "HarborLacksRuntimeLogins" => "usageSelection.reason.harborLacksLogins",
            "LessRemainingAllowance" => "usageSelection.reason.lessRemaining",
            "MoreRemainingAllowance" => "usageSelection.reason.moreRemaining",
            "UnknownUsageRankedLast" => "usageSelection.reason.unknownRankedLast",
            "ApiKeyRankedAfterSubscription" => "usageSelection.reason.apiKeyAfterSubscription",
            "MoreApiKeySpend" => "usageSelection.reason.moreApiKeySpend",
            "LowerRoutingPreference" => "usageSelection.reason.lowerPreference",
            "TieBreak" => "usageSelection.reason.tieBreak",
            "SlowerStageDuration" => "usageSelection.reason.slowerStage",
            _ => "usageSelection.reason.routing"
        };

        /// <summary>Resolve the English explanation used by CLI output; native UI translates ReasonKey instead.</summary>
        public static string ForReason(string? code) => Get(ReasonKey(code));

        /// <summary>
        /// English detail for an AtCapacity candidate (R17-1.4): "4 of 4 mission slots in use" and the expected free slot
        /// when known, or an empty string for any other reason.
        /// </summary>
        /// <param name="row">Candidate.</param>
        /// <returns>Detail text, or empty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when row is null.</exception>
        public static string CapacityDetail(CaptainSelectionCandidateView row)
        {
            ArgumentNullException.ThrowIfNull(row);
            if (row.ReasonCode != UsageSelectionReasonCodes.AtCapacity) return String.Empty;
            List<string> parts = new List<string>();
            if (row.ActiveMissionCount.HasValue && row.MaxConcurrency.HasValue)
                parts.Add(Get("usageSelection.slotsInUse").Replace("{{active}}", row.ActiveMissionCount.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
                    .Replace("{{max}}", row.MaxConcurrency.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal));
            if (row.NextReconsiderUtc.HasValue)
                parts.Add(Get("usageSelection.expectedFree").Replace("{{time}}", row.NextReconsiderUtc.Value.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC", StringComparison.Ordinal));
            return String.Join("; ", parts);
        }

        /// <summary>Resolve a human-readable English strategy label.</summary>
        public static string ForStrategy(CaptainSelectionStrategyEnum strategy) => Get(strategy switch
        {
            CaptainSelectionStrategyEnum.MostRemainingAllowance => "usageSelection.mostRemaining",
            CaptainSelectionStrategyEnum.MostUsedAllowance => "usageSelection.mostUsed",
            CaptainSelectionStrategyEnum.Fastest => "usageSelection.fastest",
            _ => "usageSelection.firstAvailable"
        });

        private static IReadOnlyDictionary<string, string> Load()
        {
            using Stream resource = typeof(UsageSelectionText).Assembly.GetManifestResourceStream("Armada.Core.UsageSelectionMessages.json")
                ?? throw new InvalidOperationException("The shared usage selection English catalog is missing from Armada.Core.");
            Dictionary<string, string> messages = JsonSerializer.Deserialize<Dictionary<string, string>>(resource)
                ?? throw new InvalidOperationException("The shared usage selection English catalog is invalid.");
            return new ReadOnlyDictionary<string, string>(messages);
        }
    }
}
