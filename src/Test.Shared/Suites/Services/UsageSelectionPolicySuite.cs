namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Explicit-strategy usage ranking (ML-0.9, ML-5.7, ML-5.8): per-login ranking by the binding window, shared login
    /// load, unknown usage after known, Observe versus Enforce gates, API-key logins, MostUsedAllowance per login, loss
    /// explanations, the unchanged server-wide ranking, and gate A4 (lowest usage picks the login with the most remaining
    /// allowance in at least 9 of 10 dispatches with seeded usage 20 or more points apart).
    /// </summary>
    public sealed class UsageSelectionPolicySuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Services.UsageSelectionPolicy";
        private static readonly DateTime _Now = new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>Build the descriptors.</summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("binding_window_decides_remaining_allowance", () =>
            {
                // A login at 10% of its five-hour window but 75% of its weekly window has 25% left; the other has 60%.
                UsageSelectionCandidate a = Fresh("cpt_a", "login:rlg_a", 10);
                a.Windows.Add(Window("weekly", 10080, 75));
                UsageSelectionCandidate b = Fresh("cpt_b", "login:rlg_b", 40);
                UsageSelectionEvaluation result = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, a, b);
                AssertEqual("cpt_b", result.SelectedCaptainId, "the binding window, not the five-hour window, decides");
                UsageSelectionCandidateResult loser = result.Candidates.Single(c => c.Candidate.CaptainId == "cpt_a");
                AssertTrue(Math.Abs(25.0 - loser.AvailablePercent!.Value) < 0.001, "25% left by the binding window");
                AssertEqual(UsageSelectionReasonCodes.LessRemainingAllowance, loser.LossReasonCode);
                AssertNull(result.Candidates.Single(c => c.Candidate.CaptainId == "cpt_b").LossReasonCode, "the winner has no loss reason");
            }));

            cases.Add(Case("server_wide_ranking_unchanged_without_override", () =>
            {
                // Different window sets are not comparable under the 1.5.0 rule, so load decides; an explicit strategy compares them.
                UsageSelectionCandidate a = Fresh("cpt_a", "login:rlg_a", 20);
                a.Capacity = 2; a.OccupiedSlots = 1;
                UsageSelectionCandidate b = Fresh("cpt_b", "login:rlg_b", 50);
                b.Windows.Add(Window("weekly", 10080, 10));
                b.Capacity = 2;
                UsageSelectionSettings settings = Settings(CaptainSelectionStrategyEnum.MostRemainingAllowance);
                AssertEqual("cpt_b", UsageSelectionPolicy.Evaluate(new[] { a, b }, settings, _Now).SelectedCaptainId, "1.5.0 order: least loaded");
                AssertEqual("cpt_b", UsageSelectionPolicy.Evaluate(new[] { a, b }, settings, _Now, false, null).SelectedCaptainId, "null options are the 1.5.0 order");
                AssertEqual("cpt_a", Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, a, b).SelectedCaptainId, "explicit: most remaining (80 over 50)");
            }));

            cases.Add(Case("captains_sharing_a_login_share_its_load", () =>
            {
                UsageSelectionCandidate a1 = Fresh("cpt_a1", "login:rlg_a", 30); a1.Capacity = 2; a1.OccupiedSlots = 1; a1.FirstAvailableRank = 2;
                UsageSelectionCandidate a2 = Fresh("cpt_a2", "login:rlg_a", 30); a2.Capacity = 2; a2.FirstAvailableRank = 0;
                UsageSelectionCandidate b1 = Fresh("cpt_b1", "login:rlg_b", 30); b1.Capacity = 2; b1.FirstAvailableRank = 1;
                UsageSelectionEvaluation result = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, a1, a2, b1);
                AssertEqual("cpt_b1", result.SelectedCaptainId, "login A is busier across its captains, so its idle captain is not counted as a free account");
                AssertEqual(UsageSelectionReasonCodes.TieBreak, result.Candidates.Single(c => c.Candidate.CaptainId == "cpt_a2").LossReasonCode);
            }));

            cases.Add(Case("unknown_usage_ranks_after_known", () =>
            {
                UsageSelectionCandidate unknown = Fresh("cpt_unknown", "login:rlg_u", 0);
                unknown.CapturedUtc = null;
                unknown.FirstAvailableRank = 0;
                UsageSelectionCandidate known = Fresh("cpt_known", "login:rlg_k", 85);
                known.FirstAvailableRank = 1;
                UsageSelectionEvaluation result = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, unknown, known);
                AssertEqual("cpt_known", result.SelectedCaptainId, "known headroom first, even when it is lower");
                UsageSelectionCandidateResult row = result.Candidates.Single(c => c.Candidate.CaptainId == "cpt_unknown");
                AssertEqual(UsageSelectionBandEnum.Unknown, row.Band);
                AssertEqual(UsageSelectionReasonCodes.UnknownUsageRankedLast, row.LossReasonCode, "the decision says unknown usage ranked last");
            }));

            cases.Add(Case("observe_ranks_without_gates_enforce_applies_them", () =>
            {
                // Under Observe an explicit strategy ranks by usage without the reserve and cooldown gates (ML-0.9).
                UsageSelectionCandidate low = Fresh("cpt_low", "login:rlg_low", 95);
                UsageSelectionCandidate cooling = Fresh("cpt_cool", "login:rlg_cool", 20);
                cooling.CooldownUntilUtc = _Now.AddMinutes(10);
                UsageSelectionEvaluation observe = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, false, low, cooling);
                AssertEqual("cpt_cool", observe.SelectedCaptainId, "no cooldown gate under Observe");
                AssertTrue(observe.Candidates.Single(c => c.Candidate.CaptainId == "cpt_low").CanSelect, "no reserve gate under Observe");
                UsageSelectionEvaluation enforce = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, low, cooling);
                AssertNull(enforce.SelectedCaptainId, "Enforce applies the reserve and cooldown gates");
                AssertEqual(UsageSelectionReasonCodes.BelowReserve, enforce.Candidates.Single(c => c.Candidate.CaptainId == "cpt_low").ReasonCode);
                AssertEqual(UsageSelectionReasonCodes.AccountCooldown, enforce.Candidates.Single(c => c.Candidate.CaptainId == "cpt_cool").ReasonCode);
            }));

            cases.Add(Case("api_key_logins_rank_after_subscriptions", () =>
            {
                UsageSelectionCandidate key = ApiKey("cpt_key", "login:rlg_key", 100);
                key.FirstAvailableRank = 0;
                UsageSelectionCandidate subscription = Fresh("cpt_sub", "login:rlg_sub", 70);
                subscription.FirstAvailableRank = 1;
                UsageSelectionEvaluation mixed = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, key, subscription);
                AssertEqual("cpt_sub", mixed.SelectedCaptainId, "a subscription login with known headroom first");
                UsageSelectionCandidateResult keyRow = mixed.Candidates.Single(c => c.Candidate.CaptainId == "cpt_key");
                AssertTrue(keyRow.CanSelect, "an API-key login stays selectable");
                AssertEqual(UsageSelectionReasonCodes.ApiKeyLogin, keyRow.ReasonCode);
                AssertEqual(UsageSelectionReasonCodes.ApiKeyRankedAfterSubscription, keyRow.LossReasonCode);

                UsageSelectionCandidate cheap = ApiKey("cpt_cheap", "login:rlg_cheap", 50);
                UsageSelectionEvaluation onlyKeys = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, key, cheap);
                AssertEqual("cpt_cheap", onlyKeys.SelectedCaptainId, "API-key-only targets rank by token spend");
                AssertEqual(UsageSelectionReasonCodes.MoreApiKeySpend, onlyKeys.Candidates.Single(c => c.Candidate.CaptainId == "cpt_key").LossReasonCode);
                AssertEqual("cpt_key", Explicit(CaptainSelectionStrategyEnum.MostUsedAllowance, true, key, cheap).SelectedCaptainId, "MostUsedAllowance drains the busier key");
            }));

            cases.Add(Case("most_used_allowance_drains_one_login_first", () =>
            {
                UsageSelectionCandidate fresh = Fresh("cpt_fresh", "login:rlg_fresh", 20);
                UsageSelectionCandidate used = Fresh("cpt_used", "login:rlg_used", 60);
                used.Windows.Add(Window("weekly", 10080, 10));
                UsageSelectionEvaluation result = Explicit(CaptainSelectionStrategyEnum.MostUsedAllowance, true, fresh, used);
                AssertEqual("cpt_used", result.SelectedCaptainId, "least remaining (40) first");
                AssertEqual(UsageSelectionReasonCodes.MoreRemainingAllowance, result.Candidates.Single(c => c.Candidate.CaptainId == "cpt_fresh").LossReasonCode);
            }));

            cases.Add(Case("routing_bucket_still_comes_first", () =>
            {
                UsageSelectionCandidate preferred = Fresh("cpt_pref", "login:rlg_a", 80);
                UsageSelectionCandidate fallback = Fresh("cpt_fall", "login:rlg_b", 5);
                fallback.RoutingBucket = 1;
                UsageSelectionEvaluation result = Explicit(CaptainSelectionStrategyEnum.MostRemainingAllowance, true, preferred, fallback);
                AssertEqual("cpt_pref", result.SelectedCaptainId, "usage ranks inside a routing bucket, never across buckets");
                AssertEqual(UsageSelectionReasonCodes.LowerRoutingPreference, result.Candidates.Single(c => c.Candidate.CaptainId == "cpt_fall").LossReasonCode);
            }));

            cases.Add(Case("gate_a4_lowest_usage_nine_of_ten", () =>
            {
                // Three Claude Code logins seeded 20 or more points apart; each dispatch consumes two points of the chosen login.
                Dictionary<string, double> used = new Dictionary<string, double>(StringComparer.Ordinal)
                {
                    ["rlg_personal"] = 15, ["rlg_foundation"] = 40, ["rlg_work"] = 65
                };
                int correct = 0;
                for (int dispatch = 0; dispatch < 10; dispatch++)
                {
                    List<UsageSelectionCandidate> candidates = used.Select((pair, index) =>
                    {
                        UsageSelectionCandidate candidate = Fresh("cpt_" + pair.Key.Substring(4), "login:" + pair.Key, pair.Value);
                        candidate.LoginId = pair.Key;
                        candidate.FirstAvailableRank = (index + dispatch) % 3;
                        return candidate;
                    }).ToList();
                    UsageSelectionEvaluation result = UsageSelectionPolicy.Evaluate(candidates, Settings(CaptainSelectionStrategyEnum.MostRemainingAllowance), _Now, false,
                        new UsageSelectionRankingOptions { ExplicitStrategy = true, GatesApply = false });
                    UsageSelectionCandidateResult chosen = result.Candidates.Single(c => c.Candidate.CaptainId == result.SelectedCaptainId);
                    string best = used.OrderBy(p => p.Value).First().Key;
                    if (chosen.Candidate.LoginId == best) correct++;
                    AssertNotNull(chosen.Candidate.LoginId, "the decision names the login");
                    AssertNotNull(chosen.AvailablePercent, "the decision names the remaining percent");
                    AssertTrue(chosen.Band == UsageSelectionBandEnum.Comfortable || chosen.Band == UsageSelectionBandEnum.Constrained, "the decision names the band");
                    used[chosen.Candidate.LoginId!] += 2;
                }
                AssertTrue(correct >= 9, "lowest usage picked the most remaining login in " + correct + " of 10 dispatches");
            }));

            return new TestSuiteDescriptor(_SuiteId, "Usage selection policy: explicit strategy per login", cases);
        }

        private static UsageSelectionSettings Settings(CaptainSelectionStrategyEnum strategy)
            => new UsageSelectionSettings { Strategy = strategy, Mode = UsageSelectionModeEnum.Observe, ReservePercent = 10, ComfortableHeadroomPercent = 20 };

        private static UsageSelectionEvaluation Explicit(CaptainSelectionStrategyEnum strategy, bool gatesApply, params UsageSelectionCandidate[] candidates)
            => UsageSelectionPolicy.Evaluate(candidates, Settings(strategy), _Now, false, new UsageSelectionRankingOptions { ExplicitStrategy = true, GatesApply = gatesApply });

        private static UsageSelectionCandidate Fresh(string id, string loginKey, double used)
            => new UsageSelectionCandidate { CaptainId = id, LoginKey = loginKey, Provider = "anthropic", Model = "opus", IdentityVerified = true,
                CapturedUtc = _Now, Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.Headers, LastAssignedUtc = _Now, Capacity = 1,
                Windows = new List<UsageSelectionWindowEvidence> { Window("five_hour", 300, used) } };

        private static UsageSelectionCandidate ApiKey(string id, string loginKey, long tokens)
            => new UsageSelectionCandidate { CaptainId = id, LoginKey = loginKey, Provider = "anthropic", Model = "opus", IdentityVerified = true,
                CapturedUtc = _Now, Status = UsageSnapshotStatusEnum.Ok, Source = UsageCaptureSourceEnum.Headers, Capacity = 1,
                IsApiKeyLogin = true, ApiKeyTokensInWindow = tokens };

        private static UsageSelectionWindowEvidence Window(string name, int minutes, double used)
            => new UsageSelectionWindowEvidence { Window = new UsageWindow { Name = name, WindowMinutes = minutes, Unit = "percent", UsedPercent = used, ResetsUtc = _Now.AddHours(3) } };

        private static TestCaseDescriptor Case(string id, Action body)
        {
            return new TestCaseDescriptor(_SuiteId, id, id.Replace('_', ' '), token =>
            {
                token.ThrowIfCancellationRequested();
                body();
                return Task.CompletedTask;
            });
        }
    }
}
