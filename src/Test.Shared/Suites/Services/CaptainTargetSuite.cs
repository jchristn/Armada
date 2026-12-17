namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Captain targets (ML-5.1, ML-5.2, ML-5.5, ML-5.11): validation per kind, the resolver's candidate set for each kind,
    /// the legacy RequestedCaptainId equivalence, the documented precedence order and strategy source, voyage assignment
    /// matchers, and the runtime login facts that gate eligibility.
    /// </summary>
    public sealed class CaptainTargetSuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Services.CaptainTarget";

        /// <summary>Build the descriptors.</summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("validate_each_kind", () =>
            {
                new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = "cpt_a" }.Validate();
                new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_a", Strict = true }.Validate();
                new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, Model = "gpt-5", Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance }.Validate();
                AssertThrows<ArgumentException>(() => new CaptainTarget { Kind = CaptainTargetKindEnum.Captain }.Validate());
                AssertThrows<ArgumentException>(() => new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = "cpt_a", LoginId = "rlg_a" }.Validate());
                AssertThrows<ArgumentException>(() => new CaptainTarget { Kind = CaptainTargetKindEnum.Login }.Validate());
                AssertThrows<ArgumentException>(() => new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_a", Runtime = AgentRuntimeEnum.Codex }.Validate());
                AssertThrows<ArgumentException>(() => new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime }.Validate());
                AssertThrows<ArgumentException>(() => new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, CaptainId = "cpt_a" }.Validate());
                AssertThrows<ArgumentException>(() => new CaptainTarget { Kind = (CaptainTargetKindEnum)99, CaptainId = "cpt_a" }.Validate());
            }));

            cases.Add(Case("resolver_candidates_for_each_kind", () =>
            {
                Captain claudeA = new Captain("claude-a", AgentRuntimeEnum.ClaudeCode) { LoginId = "rlg_a", Model = "opus" };
                Captain claudeB = new Captain("claude-b", AgentRuntimeEnum.ClaudeCode) { LoginId = "rlg_b", Model = "sonnet" };
                Captain claudeDefault = new Captain("claude-host", AgentRuntimeEnum.ClaudeCode);
                Captain codex = new Captain("codex", AgentRuntimeEnum.Codex) { LoginId = "rlg_c" };
                List<Captain> all = new List<Captain> { claudeA, claudeB, claudeDefault, codex };

                List<Captain> byCaptain = CaptainTargetResolver.Candidates(new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = claudeB.Id }, all);
                AssertEqual(1, byCaptain.Count, "captain target");
                AssertEqual(claudeB.Id, byCaptain[0].Id);

                List<Captain> byLogin = CaptainTargetResolver.Candidates(new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_a" }, all);
                AssertEqual(1, byLogin.Count, "login target");
                AssertEqual(claudeA.Id, byLogin[0].Id);

                List<Captain> byRuntime = CaptainTargetResolver.Candidates(new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode }, all);
                AssertEqual(3, byRuntime.Count, "any Claude Code includes the host default login");
                List<Captain> byModel = CaptainTargetResolver.Candidates(new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Model = "OPUS" }, all);
                AssertEqual(1, byModel.Count, "model narrows ignoring case");

                AssertEqual(UsageSelectionReasonCodes.LoginMismatch, CaptainTargetResolver.MismatchReason(new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_a" }, claudeDefault));
                AssertEqual(UsageSelectionReasonCodes.TargetMismatch, CaptainTargetResolver.MismatchReason(new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex }, claudeA));
                AssertNull(CaptainTargetResolver.MismatchReason(new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex }, codex));
            }));

            cases.Add(Case("legacy_requested_captain_equivalence", () =>
            {
                Mission captainTarget = new Mission("t") { CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = "cpt_target" } };
                AssertNull(CaptainTargetResolver.Normalize(captainTarget), "no note without a competing RequestedCaptainId");
                AssertEqual("cpt_target", captainTarget.RequestedCaptainId, "a Captain target is a requested captain");
                AssertEqual(CaptainTargetSourceEnum.Mission, captainTarget.CaptainTargetSource);

                Mission both = new Mission("t") { RequestedCaptainId = "cpt_old", CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_a" } };
                string? note = CaptainTargetResolver.Normalize(both);
                AssertNotNull(note, "the target wins and says so");
                AssertNull(both.RequestedCaptainId, "a Login target clears the requested captain");

                Mission legacy = new Mission("t") { RequestedCaptainId = "cpt_legacy", Tier = CaptainTierEnum.Premium };
                AssertNull(CaptainTargetResolver.Normalize(legacy));
                AssertEqual("cpt_legacy", legacy.RequestedCaptainId, "legacy dispatch is unchanged");
                CaptainRoutingResolution resolution = CaptainTargetResolver.Resolve(legacy, null, null, CaptainSelectionStrategyEnum.FirstAvailable);
                AssertEqual(CaptainTargetKindEnum.Captain, resolution.Target!.Kind, "RequestedCaptainId behaves as Kind=Captain");
                AssertEqual(CaptainTargetSourceEnum.Mission, resolution.TargetSource);
                AssertFalse(resolution.ExplicitStrategy, "no override keeps the server strategy");

                Mission invalid = new Mission("t") { CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login } };
                AssertThrows<ArgumentException>(() => CaptainTargetResolver.Normalize(invalid));
            }));

            cases.Add(Case("precedence_order", () =>
            {
                CaptainTarget missionTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_mission" };
                CaptainTarget stageTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance };
                CaptainAssignmentOverride voyage = new CaptainAssignmentOverride { EmployeeName = "Judge", Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostUsedAllowance };
                Employee employee = new Employee("Judge", "employee.judge") { SelectionStrategy = CaptainSelectionStrategyEnum.FirstAvailable, DefaultCaptainId = "cpt_default" };
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { LoginId = "rlg_priority" });

                Mission mission = new Mission("t") { EmployeeName = "Judge", CaptainTarget = missionTarget.Copy(), CaptainTargetSource = CaptainTargetSourceEnum.Mission };
                CaptainRoutingResolution first = CaptainTargetResolver.Resolve(mission, voyage, employee, CaptainSelectionStrategyEnum.FirstAvailable);
                AssertEqual(CaptainTargetSourceEnum.Mission, first.TargetSource, "1. the mission target");
                AssertEqual("rlg_mission", first.Target!.LoginId);
                AssertEqual(CaptainSelectionStrategyEnum.MostUsedAllowance, first.Strategy, "the voyage strategy applies when the mission target names none");
                AssertEqual(CaptainTargetSourceEnum.Voyage, first.StrategySource);

                Mission staged = new Mission("t") { EmployeeName = "Judge", CaptainTarget = stageTarget.Copy(), CaptainTargetSource = CaptainTargetSourceEnum.Stage };
                CaptainRoutingResolution second = CaptainTargetResolver.Resolve(staged, voyage, employee, CaptainSelectionStrategyEnum.FirstAvailable);
                AssertEqual(CaptainTargetSourceEnum.Voyage, second.TargetSource, "2. the voyage assignment beats the stage target");
                AssertEqual(AgentRuntimeEnum.ClaudeCode, second.Target!.Runtime);

                CaptainRoutingResolution third = CaptainTargetResolver.Resolve(staged, null, employee, CaptainSelectionStrategyEnum.FirstAvailable);
                AssertEqual(CaptainTargetSourceEnum.Stage, third.TargetSource, "3. the stage target beats employee priorities");
                AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, third.Strategy);
                AssertEqual(CaptainTargetSourceEnum.Stage, third.StrategySource);

                Mission plain = new Mission("t") { EmployeeName = "Judge" };
                CaptainRoutingResolution fourth = CaptainTargetResolver.Resolve(plain, null, employee, CaptainSelectionStrategyEnum.MostRemainingAllowance);
                AssertEqual(CaptainTargetSourceEnum.Employee, fourth.TargetSource, "4. employee priorities");
                AssertNull(fourth.Target, "priorities route through their buckets, not one target");
                AssertEqual(CaptainSelectionStrategyEnum.FirstAvailable, fourth.Strategy, "the employee strategy beats the server");
                AssertEqual(CaptainTargetSourceEnum.Employee, fourth.StrategySource);

                employee.CaptainPriorities.Clear();
                employee.SelectionStrategy = null;
                CaptainRoutingResolution fifth = CaptainTargetResolver.Resolve(plain, null, employee, CaptainSelectionStrategyEnum.MostRemainingAllowance);
                AssertEqual(CaptainTargetSourceEnum.Employee, fifth.TargetSource, "5. employee default captain");
                AssertEqual("cpt_default", fifth.Target!.CaptainId);
                AssertEqual(CaptainTargetSourceEnum.Server, fifth.StrategySource, "6. the server strategy when nothing overrides");
                AssertFalse(fifth.ExplicitStrategy);

                AssertNull(fifth.BucketTarget, "an employee default captain keeps its legacy preference path");
                Mission stageCaptain = new Mission("t") { CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = "cpt_stage" }, CaptainTargetSource = CaptainTargetSourceEnum.Stage };
                AssertEqual("cpt_stage", CaptainTargetResolver.Resolve(stageCaptain, null, null, CaptainSelectionStrategyEnum.FirstAvailable).BucketTarget?.CaptainId, "a stage Captain target builds the target bucket");

                CaptainRoutingResolution sixth = CaptainTargetResolver.Resolve(plain, null, null, CaptainSelectionStrategyEnum.FirstAvailable);
                AssertEqual(CaptainTargetSourceEnum.Server, sixth.TargetSource, "6. general buckets");
                AssertNull(sixth.Target);
            }));

            cases.Add(Case("tier_up_pins_over_target", () =>
            {
                Mission mission = new Mission("t") { RequestedCaptainId = "cpt_tiered up", TierUpCount = 1,
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_a" }, CaptainTargetSource = CaptainTargetSourceEnum.Mission };
                CaptainRoutingResolution resolution = CaptainTargetResolver.Resolve(mission, null, null, CaptainSelectionStrategyEnum.FirstAvailable);
                AssertEqual(CaptainTargetKindEnum.Captain, resolution.Target!.Kind, "the tiered-up captain routes first");
                AssertEqual("cpt_tiered up", resolution.Target.CaptainId);
                AssertNull(resolution.BucketTarget, "no RequestedTarget bucket for a pinned captain");
            }));

            cases.Add(Case("voyage_assignment_matchers", () =>
            {
                List<CaptainAssignmentOverride> assignments = new List<CaptainAssignmentOverride>
                {
                    new CaptainAssignmentOverride { EmployeeName = "*", Runtime = AgentRuntimeEnum.Codex },
                    new CaptainAssignmentOverride { EmployeeName = "Worker", LoginId = "rlg_w", Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, StrictCaptain = true }
                };
                CaptainAssignmentOverride worker = CaptainTargetResolver.ChooseAssignment(assignments, "Worker")!;
                AssertEqual("rlg_w", worker.LoginId, "an exact employee wins over the wildcard");
                CaptainTarget target = worker.ToTarget()!;
                AssertEqual(CaptainTargetKindEnum.Login, target.Kind);
                AssertTrue(target.Strict, "StrictCaptain makes the login target strict");
                AssertEqual(AgentRuntimeEnum.Codex, CaptainTargetResolver.ChooseAssignment(assignments, "Judge")!.Runtime, "the wildcard is the fallback");
                AssertNull(new CaptainAssignmentOverride("Worker", "cpt_a", null).ToTarget(), "a captain assignment routes through the requested captain");
                AssertNull(worker.Validate());
                AssertNotNull(new CaptainAssignmentOverride { EmployeeName = "Worker", CaptainId = "cpt_a", LoginId = "rlg_a" }.Validate(), "one matcher kind");
                AssertNotNull(new CaptainAssignmentOverride { EmployeeName = "Worker", Model = "x" }.Validate(), "Model needs Runtime");

                string json = JsonSerializer.Serialize(assignments);
                List<CaptainAssignmentOverride> copy = JsonSerializer.Deserialize<List<CaptainAssignmentOverride>>(json)!;
                AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, copy[1].Strategy, "typed JSON round trip");
                AssertEqual(0, JsonSerializer.Deserialize<List<CaptainAssignmentOverride>>("[{\"Employee\":\"Worker\",\"CaptainId\":\"cpt_old\"}]")!.Count(o => o.LoginId != null), "1.5.0 JSON reads with no login");
            }));

            cases.Add(Case("employee_captain_and_login_matchers", () =>
            {
                Captain a = new Captain("a", AgentRuntimeEnum.ClaudeCode) { LoginId = "rlg_a" };
                Captain b = new Captain("b", AgentRuntimeEnum.ClaudeCode) { LoginId = "rlg_b" };
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { LoginId = "rlg_a" }, a));
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { LoginId = "rlg_a" }, b));
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { CaptainId = b.Id }, b));
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { LoginId = "rlg_a", Runtime = AgentRuntimeEnum.Codex }, a), "AND with runtime");
                Employee employee = new Employee("P", "employee.worker");
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { LoginId = " " });
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee), "blank login rejected");
                employee.CaptainPriorities[0].LoginId = "rlg_a";
                AssertNull(EmployeeCaptainPrioritySelector.Validate(employee), "a login-only matcher is valid");
                employee.SelectionStrategy = (CaptainSelectionStrategyEnum)99;
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee), "invalid strategy rejected");
            }));

            cases.Add(Case("login_reason_codes_have_operator_text", () =>
            {
                string[] codes = new[]
                {
                    UsageSelectionReasonCodes.LoginMismatch, UsageSelectionReasonCodes.TargetMismatch, UsageSelectionReasonCodes.LoginSignedOut,
                    UsageSelectionReasonCodes.LoginInactive, UsageSelectionReasonCodes.LoginConcurrencyLimit, UsageSelectionReasonCodes.LoginCooldown,
                    UsageSelectionReasonCodes.ApiKeyLogin, UsageSelectionReasonCodes.HarborLacksRuntimeLogins, UsageSelectionReasonCodes.LessRemainingAllowance,
                    UsageSelectionReasonCodes.MoreRemainingAllowance, UsageSelectionReasonCodes.UnknownUsageRankedLast,
                    UsageSelectionReasonCodes.ApiKeyRankedAfterSubscription, UsageSelectionReasonCodes.MoreApiKeySpend,
                    UsageSelectionReasonCodes.LowerRoutingPreference, UsageSelectionReasonCodes.TieBreak
                };
                string generic = UsageSelectionText.ReasonKey("SomethingUnknown");
                string root = ApiSurfaceFiles.FindRepositoryRoot();
                I18nCatalog catalog = ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(Path.Combine(root, "src", "Armada.Core", "Resources", "i18n", "armada.json")))
                    ?? throw new AssertionException("catalog");
                AssertTrue(catalog.Locales.Count >= 8, "every maintained locale is present");
                HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
                List<string> missing = new List<string>();
                foreach (string code in codes)
                {
                    string key = UsageSelectionText.ReasonKey(code);
                    AssertFalse(key == generic, code + " has its own key, not the generic routing text");
                    AssertTrue(keys.Add(key), code + " has a key of its own");
                    string english = UsageSelectionText.ForReason(code);
                    AssertFalse(english == key, code + " has English text in the Core catalog");
                    AssertFalse(english.Contains('\u2014'), code + " text has no em-dash");
                    foreach (KeyValuePair<string, I18nLocalePack> locale in catalog.Locales)
                    {
                        if (locale.Value.Phrases == null || !locale.Value.Phrases.TryGetValue(key, out string? translated) || String.IsNullOrWhiteSpace(translated))
                            missing.Add(locale.Key + ": " + key);
                    }
                }

                AssertTrue(missing.Count == 0, "untranslated reason keys:\n" + String.Join("\n", missing));
            }));

            cases.Add(Case("strategy_labels_are_one_set", () =>
            {
                // UX1-T26: one label set on every surface; the enum names stay as they are.
                AssertEqual("Lowest usage", UsageSelectionText.ForStrategy(CaptainSelectionStrategyEnum.MostRemainingAllowance));
                AssertEqual("Drain one login first", UsageSelectionText.ForStrategy(CaptainSelectionStrategyEnum.MostUsedAllowance));
                AssertEqual("First available", UsageSelectionText.ForStrategy(CaptainSelectionStrategyEnum.FirstAvailable));
                CaptainTarget target = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, Strict = true };
                AssertEqual("runtime ClaudeCode, lowest usage, strict", target.Describe(), "reason text uses the label");
                target.Strategy = CaptainSelectionStrategyEnum.MostUsedAllowance;
                AssertEqual("runtime ClaudeCode, drain one login first, strict", target.Describe());
                AssertFalse(UsageSelectionText.Get("usageSelection.strategyHint").Contains("Most remaining", StringComparison.Ordinal), "the hint uses the same labels");
            }));

            cases.Add(Case("login_facts_gate_eligibility", () =>
            {
                DateTime now = DateTime.UtcNow;
                AssertNull(new RuntimeLoginRoutingFact { LoginId = "rlg_a" }.BlockingReason(now), "default facts impose no constraint");
                AssertEqual(UsageSelectionReasonCodes.LoginSignedOut, new RuntimeLoginRoutingFact { LoginId = "rlg_a", Status = RuntimeLoginStatusEnum.SignedOut }.BlockingReason(now));
                AssertEqual(UsageSelectionReasonCodes.LoginInactive, new RuntimeLoginRoutingFact { LoginId = "rlg_a", Active = false }.BlockingReason(now), "an inactive (drained) login");
                AssertEqual(UsageSelectionReasonCodes.LoginSignedOut, new RuntimeLoginRoutingFact { LoginId = "rlg_a", Exists = false, Active = false }.BlockingReason(now), "a missing login");
                AssertEqual(UsageSelectionReasonCodes.HarborLacksRuntimeLogins, new RuntimeLoginRoutingFact { LoginId = "rlg_a", HarborLacksRuntimeLogins = true, Status = RuntimeLoginStatusEnum.Unreachable }.BlockingReason(now), "an old Harbor wins over the unreachable status it causes");
                AssertEqual(UsageSelectionReasonCodes.LoginCooldown, new RuntimeLoginRoutingFact { LoginId = "rlg_a", CooldownUntilUtc = now.AddMinutes(5) }.BlockingReason(now));
                AssertNull(new RuntimeLoginRoutingFact { LoginId = "rlg_a", CooldownUntilUtc = now.AddMinutes(-5) }.BlockingReason(now), "an expired cooldown");
                AssertEqual(UsageSelectionReasonCodes.LoginConcurrencyLimit, new RuntimeLoginRoutingFact { LoginId = "rlg_a", MaxConcurrentMissions = 2, ActiveMissionCount = 2 }.BlockingReason(now));
                AssertNull(new RuntimeLoginRoutingFact { LoginId = "rlg_a", MaxConcurrentMissions = 2, ActiveMissionCount = 1 }.BlockingReason(now));
            }));

            cases.Add(new TestCaseDescriptor(_SuiteId, "default_facts_report_nothing", "The default login facts report no constraint", async token =>
            {
                Dictionary<string, RuntimeLoginRoutingFact> facts = await NoRuntimeLoginRoutingFacts.Instance.ReadAsync(null, new List<string> { "rlg_a" }, token).ConfigureAwait(false);
                AssertEqual(0, facts.Count);
                await AssertThrowsAsync<ArgumentNullException>(() => NoRuntimeLoginRoutingFacts.Instance.ReadAsync(null, null!, token)).ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(_SuiteId, "Captain targets and the target resolver", cases);
        }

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
