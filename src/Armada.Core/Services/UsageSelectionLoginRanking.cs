namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Per-login ranking for an explicit usage strategy (ML-5.7) and the loss explanation for every evaluation (ML-5.8).
    /// Within a routing bucket: logins with known headroom first, ranked by the binding window's remaining allowance
    /// (most remaining first for MostRemainingAllowance, least for MostUsedAllowance), then API-key logins (by token spend
    /// when the bucket holds only API-key logins), then unknown usage, then blocked. Ties break by the login's load across
    /// all of its captains, then routing order, then last assignment, then captain id. Pure and thread safe.
    /// </summary>
    internal static class UsageSelectionLoginRanking
    {
        internal static List<UsageSelectionCandidateResult> Order(List<UsageSelectionCandidateResult> results, CaptainSelectionStrategyEnum strategy)
        {
            bool mostUsed = strategy == CaptainSelectionStrategyEnum.MostUsedAllowance;
            Dictionary<string, double> loginLoad = LoginLoads(results);
            List<UsageSelectionCandidateResult> ordered = new List<UsageSelectionCandidateResult>();
            foreach (IGrouping<int, UsageSelectionCandidateResult> bucket in results.GroupBy(r => r.Candidate.RoutingBucket).OrderBy(g => g.Key))
            {
                List<UsageSelectionCandidateResult> rows = bucket.ToList();
                bool apiKeyOnly = rows.Where(r => r.CanSelect).All(r => r.Candidate.IsApiKeyLogin);
                ordered.AddRange(rows
                    .OrderBy(r => Tier(r))
                    .ThenBy(r => Tier(r) == 0 && r.AvailablePercent.HasValue ? (mostUsed ? r.AvailablePercent.Value : -r.AvailablePercent.Value) : 0)
                    .ThenBy(r => Tier(r) == 1 && apiKeyOnly ? Spend(r, mostUsed) : 0)
                    .ThenBy(r => loginLoad.TryGetValue(Key(r), out double load) ? load : 0)
                    .ThenBy(r => r.Candidate.FirstAvailableRank)
                    .ThenBy(r => r.Candidate.LastAssignedUtc ?? DateTime.MaxValue)
                    .ThenBy(r => r.Candidate.CaptainId, StringComparer.Ordinal));
            }
            return ordered;
        }

        internal static void ExplainLosses(List<UsageSelectionCandidateResult> ordered, CaptainSelectionStrategyEnum strategy, bool explicitRanking)
        {
            UsageSelectionCandidateResult? winner = ordered.FirstOrDefault(r => r.CanSelect);
            bool mostUsed = strategy == CaptainSelectionStrategyEnum.MostUsedAllowance;
            foreach (UsageSelectionCandidateResult row in ordered)
            {
                if (ReferenceEquals(row, winner)) { row.LossReasonCode = null; continue; }
                if (!row.CanSelect || winner == null) { row.LossReasonCode = row.ReasonCode; continue; }
                if (row.Candidate.RoutingBucket > winner.Candidate.RoutingBucket) row.LossReasonCode = UsageSelectionReasonCodes.LowerRoutingPreference;
                else if (row.Band == UsageSelectionBandEnum.Unknown && !row.Candidate.IsApiKeyLogin && winner.Band != UsageSelectionBandEnum.Unknown)
                    row.LossReasonCode = UsageSelectionReasonCodes.UnknownUsageRankedLast;
                else if (explicitRanking && row.Candidate.IsApiKeyLogin && !winner.Candidate.IsApiKeyLogin)
                    row.LossReasonCode = UsageSelectionReasonCodes.ApiKeyRankedAfterSubscription;
                else if (explicitRanking && row.Candidate.IsApiKeyLogin && winner.Candidate.IsApiKeyLogin
                    && row.Candidate.ApiKeyTokensInWindow != winner.Candidate.ApiKeyTokensInWindow)
                    row.LossReasonCode = UsageSelectionReasonCodes.MoreApiKeySpend;
                else if (!UsageSelectionPolicy.RanksByRoutingOrder(strategy) && row.AvailablePercent.HasValue && winner.AvailablePercent.HasValue
                    && Math.Abs(row.AvailablePercent.Value - winner.AvailablePercent.Value) > 0.0001)
                    row.LossReasonCode = mostUsed ? UsageSelectionReasonCodes.MoreRemainingAllowance : UsageSelectionReasonCodes.LessRemainingAllowance;
                else if (winner.Candidate.StageP50Ms.HasValue && row.Candidate.RoutingBucket == winner.Candidate.RoutingBucket
                    && (row.Candidate.StageP50Ms ?? Int64.MaxValue) > winner.Candidate.StageP50Ms.Value
                    && (strategy == CaptainSelectionStrategyEnum.Fastest || row.Candidate.StageP50Ms.HasValue))
                    row.LossReasonCode = UsageSelectionReasonCodes.SlowerStageDuration;
                else row.LossReasonCode = UsageSelectionReasonCodes.TieBreak;
            }
        }

        private static int Tier(UsageSelectionCandidateResult result)
        {
            if (result.Band == UsageSelectionBandEnum.Blocked || !result.CanSelect && result.Band != UsageSelectionBandEnum.Unknown) return 3;
            if (result.Candidate.IsApiKeyLogin && result.CanSelect) return 1;
            if (result.Band == UsageSelectionBandEnum.Unknown) return 2;
            return 0;
        }

        private static double Spend(UsageSelectionCandidateResult result, bool mostUsed)
        {
            if (!result.Candidate.ApiKeyTokensInWindow.HasValue) return Double.MaxValue;
            double spend = result.Candidate.ApiKeyTokensInWindow.Value;
            return mostUsed ? -spend : spend;
        }

        private static string Key(UsageSelectionCandidateResult result)
            => String.IsNullOrEmpty(result.Candidate.LoginKey) ? "captain:" + result.Candidate.CaptainId : result.Candidate.LoginKey!;

        // Captains that share a login share its quota, so the login's load counts every one of its captains once.
        private static Dictionary<string, double> LoginLoads(List<UsageSelectionCandidateResult> results)
        {
            Dictionary<string, double> loads = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (IGrouping<string, UsageSelectionCandidateResult> login in results.GroupBy(Key, StringComparer.Ordinal))
            {
                int occupied = login.Sum(r => Math.Max(0, r.Candidate.OccupiedSlots));
                int capacity = login.Sum(r => Math.Max(1, r.Candidate.Capacity));
                loads[login.Key] = (double)occupied / Math.Max(1, capacity);
            }
            return loads;
        }
    }
}
