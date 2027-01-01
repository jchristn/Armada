namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Captain routing with targets (ML-5.5, ML-5.6, ML-5.10, ML-5.11): the RequestedTarget bucket ahead of employee
    /// buckets, strict targets without fallback, login gates, employee login matchers and their routing explanation,
    /// Judge author rules on top of a target, and gates A3 (any Claude Code spreads ten missions over three idle captains)
    /// and A8 (employee priorities [login A, login B, runtime ClaudeCode] and a Judge stage targeting lowest usage Codex).
    /// </summary>
    public sealed class CaptainRoutingTargetsSuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Services.CaptainRoutingTargets";

        /// <summary>Build the descriptors.</summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("gate_a8_employee_login_priorities", "Employee priorities [login A, login B, runtime ClaudeCode] route in order and the decision names the matcher", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = BuildMissions(db.Driver);
                Captain loginA = Idle("login-a", AgentRuntimeEnum.ClaudeCode, "rlg_a");
                Captain loginB = Idle("login-b", AgentRuntimeEnum.ClaudeCode, "rlg_b");
                Captain hostDefault = Idle("host-default", AgentRuntimeEnum.ClaudeCode, null);
                Employee employee = new Employee("Worker", "employee.worker");
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { LoginId = "rlg_a" });
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { LoginId = "rlg_b" });
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode });
                employee.PriorityExhaustion = EmployeePriorityExhaustionEnum.Wait;
                Mission worker = new Mission("worker") { EmployeeName = "Worker" };

                CaptainAdmissionSelection first = Selection(worker, employee, new List<Captain> { hostDefault, loginB, loginA });
                Captain? chosen = await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(worker, null, first, token).ConfigureAwait(false);
                AssertEqual(loginA.Id, chosen?.Id, "login A first");
                AssertEqual("EmployeePriority1", Explain(first, chosen!).SelectedRoutingBucket, "the decision names the winning matcher");

                CaptainAdmissionSelection second = Selection(worker, employee, new List<Captain> { hostDefault, loginB });
                chosen = await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(worker, null, second, token).ConfigureAwait(false);
                AssertEqual(loginB.Id, chosen?.Id, "login B when login A is busy");
                AssertEqual("EmployeePriority2", Explain(second, chosen!).SelectedRoutingBucket);

                CaptainAdmissionSelection third = Selection(worker, employee, new List<Captain> { hostDefault });
                chosen = await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(worker, null, third, token).ConfigureAwait(false);
                AssertEqual(hostDefault.Id, chosen?.Id, "any Claude Code last");
                CaptainSelectionDecision explained = Explain(third, chosen!);
                AssertEqual("EmployeePriority3", explained.SelectedRoutingBucket);
                AssertEqual(CaptainTargetSourceEnum.Employee, explained.TargetSource, "employee priorities routed it");
            }));

            cases.Add(CaseAsync("conversation_captains_do_not_route_missions", "The server setting for the captains of conversations changes no bucket and no choice of a mission", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = BuildMissions(db.Driver);
                Captain selfHosted = Idle("selfhosted", AgentRuntimeEnum.Mux, null);
                Captain codex = Idle("codex", AgentRuntimeEnum.Codex, null);
                Mission mission = new Mission("manage") { EmployeeName = "Worker" };
                Employee employee = new Employee("Worker", "employee.worker");
                List<string> seen = new List<string>();
                foreach (bool set in new[] { false, true })
                {
                    if (set) missions.Context.Settings.Executives.CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex } };
                    CaptainAdmissionSelection selection = Selection(mission, employee, new List<Captain> { selfHosted, codex });
                    Captain? chosen = await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(mission, null, selection, token).ConfigureAwait(false);
                    AssertNotNull(chosen, "a captain was chosen");
                    seen.Add(chosen!.Id + "|" + String.Join(";", selection.RoutingBuckets.Select(b => b.ReasonCode + ":" + String.Join(",", b.Captains.Select(c => c.Id)))));
                }

                AssertEqual(seen[0], seen[1], "the same choice from the same buckets");
                AssertContains(selfHosted.Id, seen[1], "the captain that is not listed still takes missions");
            }));

            cases.Add(CaseAsync("gate_a8_judge_stage_lowest_usage_codex", "A Judge stage targeting lowest usage Codex routes to the Codex login with the most remaining allowance", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = BuildMissions(db.Driver);
                Captain busyCodex = Idle("codex-busy", AgentRuntimeEnum.Codex, "rlg_codex_a");
                Captain freshCodex = Idle("codex-fresh", AgentRuntimeEnum.Codex, "rlg_codex_b");
                Captain claude = Idle("claude", AgentRuntimeEnum.ClaudeCode, "rlg_a");
                Mission judge = new Mission("judge") { EmployeeName = "Judge", CaptainTargetSource = CaptainTargetSourceEnum.Stage,
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance } };
                CaptainAdmissionSelection selection = Selection(judge, null, new List<Captain> { claude, busyCodex, freshCodex });
                await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(judge, null, selection, token).ConfigureAwait(false);
                AssertEqual("RequestedTarget", selection.RoutingBuckets[0].ReasonCode, "the target bucket comes first");
                AssertEqual(2, selection.RoutingBuckets[0].Captains.Count, "every matching Codex login is compared together");
                AssertTrue(selection.RoutingBuckets.Skip(1).Any(b => b.Captains.Any(c => c.Id == claude.Id)), "a non-strict target keeps fallback buckets");

                Dictionary<string, double> used = new Dictionary<string, double> { [busyCodex.Id] = 75, [freshCodex.Id] = 30, [claude.Id] = 5 };
                UsageSelectionSnapshot snapshot = Snapshot(selection, used, CaptainSelectionStrategyEnum.MostRemainingAllowance);
                AssertEqual(freshCodex.Id, snapshot.Evaluation.SelectedCaptainId, "lowest usage Codex, never the Claude fallback with more headroom");
                CaptainSelectionDecision explained = new CaptainSelectionDecision { SelectedCaptainId = snapshot.Evaluation.SelectedCaptainId };
                UsageSelectionRecordBuilder.ExplainRouting(explained, snapshot);
                AssertEqual("RequestedTarget", explained.SelectedRoutingBucket);
                AssertEqual(CaptainTargetSourceEnum.Stage, explained.TargetSource);
                AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, explained.EffectiveStrategy);
                AssertEqual(CaptainTargetSourceEnum.Stage, explained.StrategySource);
                AssertEqual("rlg_codex_b", explained.SelectedLoginId);
                AssertTrue(Math.Abs(70 - explained.SelectedAvailablePercent!.Value) < 0.001, "remaining percent recorded");
                AssertEqual(UsageSelectionReasonCodes.LessRemainingAllowance, snapshot.Evaluation.Candidates.Single(c => c.Candidate.CaptainId == busyCodex.Id).LossReasonCode);
            }));

            cases.Add(CaseAsync("strict_target_has_no_fallback", "A strict login target waits for its login; other captains are LoginMismatch", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = BuildMissions(db.Driver);
                Captain other = Idle("other", AgentRuntimeEnum.ClaudeCode, "rlg_other");
                Mission mission = new Mission("strict") { EmployeeName = "Worker", CaptainTargetSource = CaptainTargetSourceEnum.Mission,
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Login, LoginId = "rlg_wanted", Strict = true } };
                CaptainAdmissionSelection selection = Selection(mission, null, new List<Captain> { other });
                AssertEqual(UsageSelectionReasonCodes.LoginMismatch, MissionCaptainRouter.EvaluateCaptainIneligibility(other, mission, selection.Eligibility)?.Code);
                AssertNull(await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(mission, null, selection, token).ConfigureAwait(false), "strict waits");

                mission.CaptainTarget!.Strict = false;
                selection = Selection(mission, null, new List<Captain> { other });
                AssertEqual(other.Id, (await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(mission, null, selection, token).ConfigureAwait(false))?.Id, "non-strict falls back");
            }));

            cases.Add(CaseAsync("login_gates_make_captains_ineligible", "Signed-out, cooling-down and full logins make their captains ineligible", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = BuildMissions(db.Driver);
                Captain signedOut = Idle("signed-out", AgentRuntimeEnum.ClaudeCode, "rlg_out");
                Captain cooling = Idle("cooling", AgentRuntimeEnum.ClaudeCode, "rlg_cool");
                Captain full = Idle("full", AgentRuntimeEnum.ClaudeCode, "rlg_full");
                Captain ok = Idle("ok", AgentRuntimeEnum.ClaudeCode, "rlg_ok");
                Mission mission = new Mission("any claude") { EmployeeName = "Worker", CaptainTargetSource = CaptainTargetSourceEnum.Mission,
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode } };
                CaptainAdmissionSelection selection = Selection(mission, null, new List<Captain> { signedOut, cooling, full, ok });
                selection.Eligibility.LoginFacts["rlg_out"] = new RuntimeLoginRoutingFact { LoginId = "rlg_out", Status = RuntimeLoginStatusEnum.SignedOut };
                selection.Eligibility.LoginFacts["rlg_cool"] = new RuntimeLoginRoutingFact { LoginId = "rlg_cool", CooldownUntilUtc = DateTime.UtcNow.AddMinutes(30) };
                selection.Eligibility.LoginFacts["rlg_full"] = new RuntimeLoginRoutingFact { LoginId = "rlg_full", MaxConcurrentMissions = 1, ActiveMissionCount = 1 };
                AssertEqual(UsageSelectionReasonCodes.LoginSignedOut, MissionCaptainRouter.EvaluateCaptainIneligibility(signedOut, mission, selection.Eligibility)?.Code);
                AssertEqual(UsageSelectionReasonCodes.LoginCooldown, MissionCaptainRouter.EvaluateCaptainIneligibility(cooling, mission, selection.Eligibility)?.Code);
                AssertEqual(UsageSelectionReasonCodes.LoginConcurrencyLimit, MissionCaptainRouter.EvaluateCaptainIneligibility(full, mission, selection.Eligibility)?.Code);
                AssertEqual(ok.Id, (await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(mission, null, selection, token).ConfigureAwait(false))?.Id);
            }));

            cases.Add(CaseAsync("judge_author_rules_apply_on_top_of_a_target", "When the only target captain authored the work, a strict target waits and a non-strict one falls back", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = BuildMissions(db.Driver);
                Captain author = Idle("author", AgentRuntimeEnum.Codex, "rlg_author");
                Captain reviewer = Idle("reviewer", AgentRuntimeEnum.ClaudeCode, "rlg_reviewer");
                Mission judge = new Mission("judge") { EmployeeName = "Judge", CaptainTargetSource = CaptainTargetSourceEnum.Stage,
                    CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Codex, Strict = true } };
                CaptainAdmissionSelection selection = Selection(judge, null, new List<Captain> { author, reviewer });
                selection.Eligibility.ExcludedAuthors.Add(author.Id);
                AssertEqual("ReviewAuthorExcluded", MissionCaptainRouter.EvaluateCaptainIneligibility(author, judge, selection.Eligibility)?.Code, "the reason is recorded");
                AssertNull(await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(judge, null, selection, token).ConfigureAwait(false), "strict waits");

                judge.CaptainTarget!.Strict = false;
                selection = Selection(judge, null, new List<Captain> { author, reviewer });
                selection.Eligibility.ExcludedAuthors.Add(author.Id);
                AssertEqual(reviewer.Id, (await missions.Context.MissionCaptainRouter.FindRoutedCaptainAsync(judge, null, selection, token).ConfigureAwait(false))?.Id, "non-strict falls back");
            }));

            cases.Add(CaseAsync("gate_a3_any_claude_code_spreads_work", "Any Claude Code: ten missions run on all three idle captains and none is skipped while idle", async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionService missions = BuildMissions(db.Driver);
                Vessel vessel = await AddVesselAsync(db.Driver).ConfigureAwait(false);
                List<Captain> claude = new List<Captain>();
                for (int i = 0; i < 3; i++)
                {
                    Captain captain = new Captain("claude-" + i, AgentRuntimeEnum.ClaudeCode) { MaxConcurrency = 1 };
                    claude.Add(await db.Driver.Captains.CreateAsync(captain, token).ConfigureAwait(false));
                }
                Captain codex = await db.Driver.Captains.CreateAsync(new Captain("codex", AgentRuntimeEnum.Codex) { MaxConcurrency = 1 }, token).ConfigureAwait(false);
                // One voyage, so the vessel's voyage slot does not serialize the missions (MaxParallelMissionsPerVoyage is 4).
                Voyage voyage = await db.Driver.Voyages.CreateAsync(new Voyage("any claude code") { Status = VoyageStatusEnum.Open }, token).ConfigureAwait(false);
                List<Mission> work = new List<Mission>();
                for (int i = 0; i < 10; i++)
                {
                    Mission mission = new Mission("any claude " + i, "do the work") { VesselId = vessel.Id, VoyageId = voyage.Id, EmployeeName = "Worker",
                        CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strict = true } };
                    CaptainTargetResolver.Normalize(mission);
                    work.Add(await db.Driver.Missions.CreateAsync(mission, token).ConfigureAwait(false));
                }
                AssertEqual(CaptainTargetKindEnum.Runtime, (await db.Driver.Missions.ReadAsync(work[0].Id, token).ConfigureAwait(false))!.CaptainTarget?.Kind, "the target is stored in typed columns");

                HashSet<string> ran = new HashSet<string>(StringComparer.Ordinal);
                for (int round = 0; round < 6 && work.Any(m => m.Status == MissionStatusEnum.Pending); round++)
                {
                    int pending = work.Count(m => m.Status == MissionStatusEnum.Pending);
                    List<Mission> assigned = new List<Mission>();
                    foreach (Mission mission in work.Where(m => m.Status == MissionStatusEnum.Pending).ToList())
                    {
                        if (!await missions.TryAssignAsync(mission, vessel, token).ConfigureAwait(false)) continue;
                        Mission read = (await db.Driver.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
                        assigned.Add(read);
                        mission.Status = read.Status;
                    }
                    AssertEqual(Math.Min(3, pending), assigned.Count, "round " + round + ": every idle captain takes work");
                    foreach (Mission done in assigned)
                    {
                        AssertNotNull(done.CaptainId, "assigned");
                        AssertTrue(claude.Any(c => c.Id == done.CaptainId), "only Claude Code captains run Claude Code work");
                        ran.Add(done.CaptainId!);
                        await db.Driver.Captains.TryReleaseFromMissionAsync(done.CaptainId!, done.Id, token).ConfigureAwait(false);
                        done.Status = MissionStatusEnum.Complete;
                        await db.Driver.Missions.UpdateAsync(done, token).ConfigureAwait(false);
                        work.Single(m => m.Id == done.Id).Status = MissionStatusEnum.Complete;
                    }
                }
                AssertEqual(0, work.Count(m => m.Status == MissionStatusEnum.Pending), "all ten missions ran");
                AssertEqual(3, ran.Count, "all three captains ran work");
                AssertFalse(ran.Contains(codex.Id), "the Codex captain never ran Claude Code work");
            }));

            return new TestSuiteDescriptor(_SuiteId, "Captain routing with captain targets", cases);
        }

        private static MissionService BuildMissions(DatabaseDriver db)
        {
            LoggingModule logging = LocalLogging.Create();
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_target_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_target_repos_" + Guid.NewGuid().ToString("N"));
            DirCreatingGitService git = new DirCreatingGitService();
            IDockService docks = new DockService(logging, db, settings, git);
            CaptainService captains = new CaptainService(logging, db, settings, git, docks);
            MissionService missions = new MissionService(logging, db, settings, docks, captains, git: git);
            int pid = 7000;
            captains.OnLaunchAgent = (_, _, _) => Task.FromResult(Interlocked.Increment(ref pid));
            missions.OnGetMissionOutput = _ => "target output";
            return missions;
        }

        private static async Task<Vessel> AddVesselAsync(DatabaseDriver db)
        {
            Vessel vessel = new Vessel("target-vessel", "https://github.com/test/repo.git");
            vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_target_bare_" + Guid.NewGuid().ToString("N"));
            vessel.WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_target_work_" + Guid.NewGuid().ToString("N"));
            vessel.DefaultBranch = "main";
            return await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);
        }

        private static Captain Idle(string name, AgentRuntimeEnum runtime, string? loginId)
            => new Captain(name, runtime) { LoginId = loginId, State = CaptainStateEnum.Idle, MaxConcurrency = 1 };

        private static CaptainAdmissionSelection Selection(Mission mission, Employee? employee, List<Captain> captains)
        {
            CaptainEligibilityContext context = new CaptainEligibilityContext { RoutingEmployeeName = MissionCaptainRouter.RoutingEmployeeName(mission), Employee = employee };
            context.Routing = CaptainTargetResolver.Resolve(mission, null, employee, CaptainSelectionStrategyEnum.FirstAvailable);
            return new CaptainAdmissionSelection { Mission = mission, Eligibility = context, Visible = captains.ToList(), Available = captains.ToList() };
        }

        private static CaptainSelectionDecision Explain(CaptainAdmissionSelection selection, Captain chosen)
        {
            UsageSelectionSnapshot snapshot = Snapshot(selection, new Dictionary<string, double>(), CaptainSelectionStrategyEnum.FirstAvailable);
            snapshot.ActualCaptainId = chosen.Id;
            CaptainSelectionDecision decision = new CaptainSelectionDecision { SelectedCaptainId = chosen.Id };
            UsageSelectionRecordBuilder.ExplainRouting(decision, snapshot);
            return decision;
        }

        // The usage evaluation the admission pipeline runs, over the selection's routing buckets, with seeded usage.
        private static UsageSelectionSnapshot Snapshot(CaptainAdmissionSelection selection, Dictionary<string, double> used, CaptainSelectionStrategyEnum serverStrategy)
        {
            DateTime now = DateTime.UtcNow;
            UsageSelectionSettings settings = new UsageSelectionSettings { Strategy = serverStrategy, Mode = UsageSelectionModeEnum.Observe };
            UsageSelectionSnapshot snapshot = new UsageSelectionSnapshot { Settings = settings, EvaluatedUtc = now, Routing = selection.Eligibility.Routing,
                Captains = selection.Visible.ToDictionary(c => c.Id, StringComparer.Ordinal), BucketReasons = selection.RoutingBuckets.Select(b => b.ReasonCode).ToList() };
            List<UsageSelectionCandidate> inputs = new List<UsageSelectionCandidate>();
            int rank = 0;
            for (int bucket = 0; bucket < selection.RoutingBuckets.Count; bucket++)
            {
                foreach (Captain captain in selection.RoutingBuckets[bucket].Captains)
                {
                    UsageSelectionCandidate candidate = new UsageSelectionCandidate { CaptainId = captain.Id, LoginId = captain.LoginId, LoginKey = CaptainTargetResolver.LoginKey(captain, null),
                        Provider = captain.Runtime.ToString(), Model = captain.Model, RoutingBucket = bucket, FirstAvailableRank = rank++, Capacity = 1 };
                    if (used.TryGetValue(captain.Id, out double percent))
                    {
                        candidate.IdentityVerified = true; candidate.CapturedUtc = now; candidate.Status = UsageSnapshotStatusEnum.Ok; candidate.Source = UsageCaptureSourceEnum.Headers;
                        candidate.Windows.Add(new UsageSelectionWindowEvidence { Window = new UsageWindow { Name = "five_hour", WindowMinutes = 300, Unit = "percent", UsedPercent = percent, ResetsUtc = now.AddHours(2) } });
                    }
                    inputs.Add(candidate);
                }
            }
            UsageSelectionSettings evaluation = settings;
            UsageSelectionRankingOptions? ranking = null;
            if (snapshot.Routing.ExplicitStrategy)
            {
                evaluation = settings.Copy();
                evaluation.Strategy = snapshot.Routing.Strategy;
                ranking = new UsageSelectionRankingOptions { ExplicitStrategy = true, GatesApply = false };
            }
            snapshot.Evaluation = UsageSelectionPolicy.Evaluate(inputs, evaluation, now, false, ranking);
            return snapshot;
        }

        private static TestCaseDescriptor CaseAsync(string id, string name, Func<CancellationToken, Task> body)
            => new TestCaseDescriptor(_SuiteId, id, name, body);
    }
}
