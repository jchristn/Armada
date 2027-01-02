namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Protocol;
    using Armada.Core.Settings;

    /// <summary>
    /// Pure deterministic usage ranking inside precomputed routing buckets. No I/O, mutation, claims or probes.
    /// Thread safe when callers do not mutate the supplied settings/evidence during evaluation.
    /// </summary>
    public static class UsageSelectionPolicy
    {
        /// <summary>Algorithm identifier stored with every future durable decision.</summary>
        public const string AlgorithmVersion = "usage-bands-v2";

        /// <summary>Evaluate an entire bounded eligible-candidate set using the supplied UTC clock.</summary>
        /// <param name="candidates">Already scoped candidates with existing routing/safety fences.</param>
        /// <param name="settings">Validated effective policy.</param>
        /// <param name="nowUtc">Evaluation time; never read from the system clock here.</param>
        /// <param name="allowSoftReserveException">An already-authorized exception to the protected reserve only.</param>
        /// <returns>A hypothetical enforced outcome regardless of rollout mode.</returns>
        /// <exception cref="ArgumentNullException">Candidates or settings are null.</exception>
        /// <exception cref="ArgumentException">Input IDs are missing/duplicated or settings are inconsistent.</exception>
        public static UsageSelectionEvaluation Evaluate(IReadOnlyList<UsageSelectionCandidate> candidates,
            UsageSelectionSettings settings, DateTime nowUtc, bool allowSoftReserveException = false)
            => Evaluate(candidates, settings, nowUtc, allowSoftReserveException, null);

        /// <summary>
        /// Evaluate an entire bounded eligible-candidate set with explicit-strategy ranking options (ML-0.9, ML-5.7).
        /// Null options rank exactly as the overload without them.
        /// </summary>
        /// <param name="candidates">Already scoped candidates with existing routing/safety fences.</param>
        /// <param name="settings">Validated effective policy; its Strategy is the strategy ranked by.</param>
        /// <param name="nowUtc">Evaluation time; never read from the system clock here.</param>
        /// <param name="allowSoftReserveException">An already-authorized exception to the protected reserve only.</param>
        /// <param name="options">Explicit-strategy ranking options, or null.</param>
        /// <returns>A hypothetical outcome; with GatesApply false, the reserve and cooldown gates are not applied.</returns>
        /// <exception cref="ArgumentNullException">Candidates or settings are null.</exception>
        /// <exception cref="ArgumentException">Input IDs are missing/duplicated or settings are inconsistent.</exception>
        public static UsageSelectionEvaluation Evaluate(IReadOnlyList<UsageSelectionCandidate> candidates,
            UsageSelectionSettings settings, DateTime nowUtc, bool allowSoftReserveException, UsageSelectionRankingOptions? options)
        {
            ArgumentNullException.ThrowIfNull(candidates);
            ArgumentNullException.ThrowIfNull(settings);
            settings.Validate();
            UsageSelectionRankingOptions ranking = options ?? new UsageSelectionRankingOptions();
            // FirstAvailable and Fastest rank by routing order (Fastest's speed order is applied when routing builds the buckets).
            bool explicitRanking = ranking.ExplicitStrategy && !RanksByRoutingOrder(settings.Strategy);

            UsageSelectionEvaluation evaluation = new UsageSelectionEvaluation();
            if (candidates.Count > settings.MaximumCandidates)
            {
                evaluation.CandidateLimitExceeded = true;
                evaluation.ReasonCode = UsageSelectionReasonCodes.CandidateLimitExceeded;
                return evaluation;
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (UsageSelectionCandidate candidate in candidates)
            {
                if (candidate == null || String.IsNullOrWhiteSpace(candidate.CaptainId) || !ids.Add(candidate.CaptainId))
                    throw new ArgumentException("Selection candidates must have distinct nonempty captain IDs.", nameof(candidates));
                UsageSelectionCandidateResult result = EvaluateCandidate(candidate, settings, nowUtc, allowSoftReserveException, ranking.GatesApply);
                // An API-key login has no plan windows, so unknown plan usage is expected; an explicit strategy ranks it
                // after subscription logins with known headroom instead of holding it as unknown.
                if (explicitRanking && candidate.IsApiKeyLogin && result.Band == UsageSelectionBandEnum.Unknown)
                {
                    result.CanSelect = true;
                    result.ReasonCode = UsageSelectionReasonCodes.ApiKeyLogin;
                    result.NextReconsiderUtc = null;
                }
                evaluation.Candidates.Add(result);
            }

            List<UsageSelectionCandidateResult> ordered = explicitRanking
                ? UsageSelectionLoginRanking.Order(evaluation.Candidates, settings.Strategy)
                : Order(evaluation.Candidates, settings.Strategy);
            evaluation.Candidates = ordered;
            evaluation.SelectedCaptainId = ordered.FirstOrDefault(r => r.CanSelect)?.Candidate.CaptainId;
            UsageSelectionLoginRanking.ExplainLosses(ordered, settings.Strategy, explicitRanking);
            if (evaluation.SelectedCaptainId != null) evaluation.ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom;
            else if (ordered.Count == 0) evaluation.ReasonCode = UsageSelectionReasonCodes.NoEligibleCaptain;
            else evaluation.ReasonCode = ordered[0].ReasonCode;
            return evaluation;
        }

        private static List<UsageSelectionCandidateResult> Order(List<UsageSelectionCandidateResult> results, CaptainSelectionStrategyEnum strategy)
        {
            bool firstAvailable = RanksByRoutingOrder(strategy);
            bool mostUsed = strategy == CaptainSelectionStrategyEnum.MostUsedAllowance;

            // A pairwise comparable-window comparator can be non-transitive when a third provider is present.
            // Compare percentages only inside a whole equal-bucket/band group with one common semantic key.
            IEnumerable<IEnumerable<UsageSelectionCandidateResult>> groups = results
                .GroupBy(r => new { r.Candidate.RoutingBucket, Band = BandOrder(r.Band, strategy) })
                .OrderBy(g => g.Key.RoutingBucket)
                .ThenBy(g => g.Key.Band);

            List<UsageSelectionCandidateResult> ordered = new List<UsageSelectionCandidateResult>();
            foreach (IEnumerable<UsageSelectionCandidateResult> group in groups)
            {
                List<UsageSelectionCandidateResult> rows = group.ToList();
                string? key = rows[0].ComparableWindowKey;
                bool comparable = !firstAvailable && key != null && rows.All(r => r.ComparableWindowKey == key && r.AvailablePercent.HasValue);
                // R17-5.18: observed stage speed breaks a load tie when every captain in the group has one.
                bool speedComparable = !firstAvailable && rows.Count > 1 && rows.All(r => r.Candidate.StageP50Ms.HasValue);

                IOrderedEnumerable<UsageSelectionCandidateResult> sorted = rows
                    .OrderBy(r => firstAvailable ? r.Candidate.FirstAvailableRank : 0)
                    .ThenBy(r => comparable ? (mostUsed ? r.AvailablePercent : -r.AvailablePercent) : null)
                    .ThenBy(r => firstAvailable ? 0 : Load(r.Candidate))
                    .ThenBy(r => speedComparable ? r.Candidate.StageP50Ms!.Value : 0)
                    .ThenBy(r => r.Candidate.LastAssignedUtc ?? DateTime.MaxValue)
                    .ThenBy(r => r.Candidate.CaptainId, StringComparer.Ordinal);
                ordered.AddRange(sorted);
            }
            return ordered;
        }

        /// <summary>
        /// Whether a strategy ranks inside a bucket by routing order rather than by usage: FirstAvailable, and Fastest (whose
        /// speed order routing applies when it builds the buckets).
        /// </summary>
        /// <param name="strategy">Strategy.</param>
        /// <returns>True for FirstAvailable and Fastest.</returns>
        public static bool RanksByRoutingOrder(CaptainSelectionStrategyEnum strategy)
            => strategy == CaptainSelectionStrategyEnum.FirstAvailable || strategy == CaptainSelectionStrategyEnum.Fastest;

        private static int BandOrder(UsageSelectionBandEnum band, CaptainSelectionStrategyEnum strategy)
        {
            if (RanksByRoutingOrder(strategy))
            {
                if (band == UsageSelectionBandEnum.Blocked) return 2;
                if (band == UsageSelectionBandEnum.Unknown) return 1;
                return 0;
            }
            if (strategy == CaptainSelectionStrategyEnum.MostUsedAllowance)
            {
                if (band == UsageSelectionBandEnum.Constrained) return 0;
                if (band == UsageSelectionBandEnum.Comfortable) return 1;
            }
            return (int)band;
        }

        private static double Load(UsageSelectionCandidate candidate)
            => (double)Math.Max(0, candidate.OccupiedSlots) / Math.Max(1, candidate.Capacity);

        private static UsageSelectionCandidateResult EvaluateCandidate(UsageSelectionCandidate candidate,
            UsageSelectionSettings settings, DateTime nowUtc, bool exception, bool gatesApply)
        {
            UsageSelectionCandidateResult result = new UsageSelectionCandidateResult { Candidate = candidate };

            string? gate = HardGate(candidate, nowUtc, gatesApply);
            if (gate != null)
            {
                DateTime? next = gate == UsageSelectionReasonCodes.AccountCooldown ? candidate.CooldownUntilUtc
                    : gate == UsageSelectionReasonCodes.AtCapacity ? candidate.ExpectedFreeUtc : null;
                // Show the account's headroom even when a routing or capacity gate blocks the captain, so an operator can
                // tell whether allowing fallback would help. Display only: a blocked candidate is never compared or chosen.
                if (EvidenceGate(candidate, settings, nowUtc) == null)
                {
                    UsageSelectionWindowSummary display = SummarizeWindows(candidate, nowUtc);
                    if (!display.Unknown && !display.Exhausted) result.AvailablePercent = display.Available;
                }
                return Block(result, gate, next);
            }

            string? unknownEvidence = EvidenceGate(candidate, settings, nowUtc);
            if (unknownEvidence != null) return Unknown(result, unknownEvidence, settings, nowUtc);

            UsageSelectionWindowSummary windows = SummarizeWindows(candidate, nowUtc);
            result.AvailablePercent = windows.Available;
            DateTime? reset = windows.UnknownReset ? null : windows.NextReset;
            if (windows.Exhausted) return Block(result, UsageSelectionReasonCodes.AccountQuotaExhausted, reset);
            if (windows.Unknown || !windows.Available.HasValue) return Unknown(result, windows.UnknownReason, settings, nowUtc);

            double required = (exception ? 0 : settings.ReservePercent) + settings.PerAttemptReservationPercent;
            if (gatesApply && windows.Available.Value < required) return Block(result, UsageSelectionReasonCodes.BelowReserve, reset);

            result.Band = windows.Available.Value >= settings.ComfortableHeadroomPercent
                ? UsageSelectionBandEnum.Comfortable
                : UsageSelectionBandEnum.Constrained;
            result.CanSelect = true;
            result.ReasonCode = exception ? UsageSelectionReasonCodes.AuthorizedReserveException : UsageSelectionReasonCodes.SufficientHeadroom;
            result.ComparableWindowKey = String.IsNullOrWhiteSpace(candidate.Provider)
                ? null
                : candidate.Provider.Trim().ToLowerInvariant() + ":" + String.Join("|", windows.ComparableKeys.OrderBy(k => k, StringComparer.Ordinal));
            return result;
        }

        // Gates that block regardless of evidence quality. Order matters: the first match is the reported reason.
        private static string? HardGate(UsageSelectionCandidate candidate, DateTime nowUtc, bool gatesApply)
        {
            if (!String.IsNullOrEmpty(candidate.IneligibilityReason)) return candidate.IneligibilityReason;
            if (candidate.Capacity < 1 || candidate.OccupiedSlots < 0 || candidate.OccupiedSlots >= candidate.Capacity)
                return UsageSelectionReasonCodes.AtCapacity;
            if (candidate.HasAuthoritativeQuotaHold) return UsageSelectionReasonCodes.AccountQuotaExhausted;
            if (gatesApply && candidate.CooldownUntilUtc > nowUtc) return UsageSelectionReasonCodes.AccountCooldown;
            return null;
        }

        // Account-level evidence checks; any failure makes the candidate Unknown rather than blocked.
        private static string? EvidenceGate(UsageSelectionCandidate candidate, UsageSelectionSettings settings, DateTime nowUtc)
        {
            if (!candidate.IdentityVerified) return candidate.UsageCaptureOff ? UsageSelectionReasonCodes.UsageCaptureDisabled : UsageSelectionReasonCodes.UsageIdentityUnknown;
            if (!candidate.ConfigurationMatches) return UsageSelectionReasonCodes.UsageConfigurationChanged;
            if (!candidate.CapturedUtc.HasValue) return UsageSelectionReasonCodes.UsageMissing;
            if (candidate.CapturedUtc.Value > nowUtc + UsageQuotaPolicy.MaximumFutureSkew) return UsageSelectionReasonCodes.FutureObservation;

            TimeSpan horizon = UsageQuotaPolicy.FreshnessHorizon(candidate.EffectiveCaptureIntervalSeconds);
            if (horizon.TotalSeconds > settings.MaximumFreshnessSeconds) horizon = TimeSpan.FromSeconds(settings.MaximumFreshnessSeconds);
            if (nowUtc - candidate.CapturedUtc.Value > horizon) return UsageSelectionReasonCodes.UsageStale;

            bool authoritative = candidate.Status == UsageSnapshotStatusEnum.Ok
                && candidate.Source != UsageCaptureSourceEnum.Derived
                && Enum.IsDefined(typeof(UsageCaptureSourceEnum), candidate.Source);
            return authoritative ? null : UsageSelectionReasonCodes.UsageNotAuthoritative;
        }

        private static UsageSelectionWindowSummary SummarizeWindows(UsageSelectionCandidate candidate, DateTime nowUtc)
        {
            UsageSelectionWindowSummary summary = new UsageSelectionWindowSummary
            {
                Unknown = candidate.HasUncertainDebt,
                UnknownReason = candidate.HasUncertainDebt ? UsageSelectionReasonCodes.UsageUncertainDebt : UsageSelectionReasonCodes.NoApplicableWindows
            };

            foreach (UsageSelectionWindowEvidence evidence in candidate.Windows ?? new List<UsageSelectionWindowEvidence>())
            {
                if (evidence == null || evidence.Window == null)
                {
                    summary.MarkUnknown(UsageSelectionReasonCodes.UsageEvidenceInvalid);
                    continue;
                }

                UsageWindow window = evidence.Window;
                // A limit of a model group the captain's model is not in says nothing about this captain.
                if (!AntigravityModelGroups.Applies(window, candidate.Model)) continue;
                if (!String.IsNullOrWhiteSpace(window.Model))
                {
                    if (String.IsNullOrWhiteSpace(candidate.Model))
                    {
                        summary.MarkUnknown(UsageSelectionReasonCodes.UsageModelUnknown);
                        continue;
                    }
                    // A window for another model does not apply to this captain.
                    if (!String.Equals(window.Model.Trim(), candidate.Model.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                }
                if (!String.IsNullOrEmpty(window.Scope) && !evidence.ScopeApplies)
                {
                    summary.MarkUnknown(UsageSelectionReasonCodes.UsageScopeUnknown);
                    continue;
                }
                if (!evidence.WindowIdentityConfirmed || window.ResetsUtc <= nowUtc)
                {
                    summary.MarkUnknown(UsageSelectionReasonCodes.AwaitingFreshUsage);
                    continue;
                }

                double? percent = window.UsedPercent;
                if (!percent.HasValue && window.Used.HasValue && window.Limit > 0 && !String.IsNullOrWhiteSpace(window.Unit))
                    percent = (double)window.Used.Value / window.Limit.Value * 100;

                // Proven exhaustion is recorded before validity checks so a malformed estimate cannot hide it.
                if (percent.HasValue && FiniteNonnegative(percent.Value) && percent.Value >= 100)
                {
                    summary.Exhausted = true;
                    summary.RecordReset(window.ResetsUtc);
                }

                bool valid = percent.HasValue && FiniteNonnegative(percent.Value)
                    && FiniteNonnegative(evidence.ActiveReservationPercent) && FiniteNonnegative(evidence.UnsettledPercent)
                    && !(window.Limit < 0) && !(window.Used < 0);
                if (!valid)
                {
                    summary.MarkUnknown(UsageSelectionReasonCodes.UsageEvidenceInvalid);
                    continue;
                }

                double headroom = Math.Max(0, 100 - percent!.Value - evidence.ActiveReservationPercent - evidence.UnsettledPercent);
                summary.Available = summary.Available.HasValue ? Math.Min(summary.Available.Value, headroom) : headroom;
                summary.RecordReset(window.ResetsUtc);
                summary.ComparableKeys.Add(window.Name.Trim().ToLowerInvariant() + "/" + window.WindowMinutes + "/"
                    + window.Model?.Trim().ToLowerInvariant() + "/" + window.Scope + "/" + window.Unit);
            }
            return summary;
        }

        private static UsageSelectionCandidateResult Block(UsageSelectionCandidateResult result, string reason, DateTime? next)
        {
            result.Band = UsageSelectionBandEnum.Blocked;
            result.ReasonCode = reason;
            result.NextReconsiderUtc = next;
            result.CanSelect = false;
            return result;
        }

        private static UsageSelectionCandidateResult Unknown(UsageSelectionCandidateResult result, string reason, UsageSelectionSettings settings, DateTime nowUtc)
        {
            result.Band = UsageSelectionBandEnum.Unknown;
            result.ReasonCode = reason;
            result.CanSelect = settings.UnknownUsageBehavior == UsageUnknownBehaviorEnum.AllowDeprioritized;
            result.NextReconsiderUtc = nowUtc.AddSeconds(settings.UnknownRetrySeconds);
            return result;
        }

        private static bool FiniteNonnegative(double number) => !Double.IsNaN(number) && !Double.IsInfinity(number) && number >= 0;
    }
}
