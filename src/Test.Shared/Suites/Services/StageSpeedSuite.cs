namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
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
    /// Route by speed (R17-5.17 to R17-5.21): the observed stage duration per captain and employee, the tie-break among
    /// otherwise equal captains, the Fastest strategy, strict pins left alone, the 1.6.0 order without statistics, and the
    /// explanation when speed decided.
    /// </summary>
    public sealed class StageSpeedSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.StageSpeed";
        private const string SpeedEvent = "mission.routing_speed";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("compute_percentiles_fleet_median_slow", "p50 and p95 by nearest rank, ranked from 3 samples, the fleet median over ranked captains, slow above 5 times it, employees without case", TestTags.Positive, () =>
            {
                List<StageDurationSample> samples = new List<StageDurationSample>();
                samples.AddRange(Durations("cpt_fast", "Worker", 60000, 60000, 72000, 90000));
                samples.AddRange(Durations("cpt_mid", "worker", 70000, 80000, 90000));
                samples.AddRange(Durations("cpt_slow", "Worker", 2280000, 2400000, 2500000));
                samples.AddRange(Durations("cpt_new", "Worker", 10000));
                StageSpeedReport report = StageSpeedService.Compute(samples, 50, DateTime.UtcNow);

                StageDurationObservation fast = Find(report, "cpt_fast", "Worker");
                AssertEqual(4, fast.Samples);
                AssertEqual(60000L, fast.P50Ms, "nearest-rank median of four is the second");
                AssertEqual(90000L, fast.P95Ms);
                AssertTrue(fast.Ranked);
                AssertEqual(80000L, fast.FleetMedianMs, "median of the ranked p50s 60000, 80000 and 2400000");
                AssertFalse(fast.Slow);
                AssertTrue(Find(report, "cpt_slow", "Worker").Slow, "2400000 is more than 5 times 80000");
                AssertTrue(report.Captains.Single(c => c.CaptainId == "cpt_slow").Slow, "the captain is slow for an employee");
                StageDurationObservation fresh = Find(report, "cpt_new", "Worker");
                AssertFalse(fresh.Ranked, "one sample is not enough to rank");
                AssertFalse(fresh.Slow);

                Dictionary<string, long> ranked = StageSpeedService.RankedP50(report, "WORKER");
                AssertEqual(3, ranked.Count, "only ranked captains, employee without case");
                AssertFalse(ranked.ContainsKey("cpt_new"));
                AssertEqual(0, StageSpeedService.Compute(new List<StageDurationSample>(), 50, DateTime.UtcNow).Captains.Count);
                AssertEqual("45 s", StageSpeedService.Describe(45000));
                AssertEqual("1.2 min", StageSpeedService.Describe(72000));
                AssertEqual("38 min", StageSpeedService.Describe(2280000));
                AssertEqual("2.5 h", StageSpeedService.Describe(9000000));
                return Task.CompletedTask;
            }));

            cases.Add(Case("one_ranked_captain_has_no_fleet_median", "With a single ranked captain for an employee there is no fleet median and nobody is slow", TestTags.Negative, () =>
            {
                StageSpeedReport report = StageSpeedService.Compute(Durations("cpt_only", "Judge", 5000000, 6000000, 7000000), 50, DateTime.UtcNow);
                StageDurationObservation only = Find(report, "cpt_only", "Judge");
                AssertNull(only.FleetMedianMs);
                AssertFalse(only.Slow);
                return Task.CompletedTask;
            }));

            cases.Add(Case("read_recent_durations_filters", "The duration read keeps completed, non-evaluation stages, the newest window per captain and employee, and filters by tenant", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                DateTime now = DateTime.UtcNow;
                for (int i = 0; i < 7; i++) await SeedAsync(db, "cpt_window", "Worker", 1000 * (i + 1), now.AddMinutes(-i)).ConfigureAwait(false);
                await SeedAsync(db, "cpt_window", "Worker", 999999, now.AddMinutes(1), StageDispositionEnum.Failed).ConfigureAwait(false);
                await SeedAsync(db, "cpt_window", "Worker", 888888, now.AddMinutes(2), StageDispositionEnum.Completed, evaluation: true).ConfigureAwait(false);
                await SeedAsync(db, "cpt_tenant", "Judge", 4000, now, tenantId: "ten_speed").ConfigureAwait(false);

                List<StageDurationSample> all = await db.StageOutcomes.ReadRecentStageDurationsAsync(null, 5).ConfigureAwait(false);
                List<StageDurationSample> window = all.Where(s => s.CaptainId == "cpt_window").ToList();
                AssertEqual(5, window.Count, "the window per captain and employee");
                AssertEqual(5000L, window.Max(s => s.DurationMs), "the newest five, not the failed or evaluation stages");
                AssertTrue(all.Any(s => s.CaptainId == "cpt_tenant"), "every tenant without a filter");
                List<StageDurationSample> tenant = await db.StageOutcomes.ReadRecentStageDurationsAsync("ten_speed", 5).ConfigureAwait(false);
                AssertEqual(1, tenant.Count, "the tenant filter");
                AssertEqual("cpt_tenant", tenant[0].CaptainId);
            }));

            cases.Add(Case("tie_break_prefers_faster", "Among otherwise equal captains the faster one for the employee takes the stage, and the decision is recorded", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Harness h = await BuildAsync(testDb.Driver).ConfigureAwait(false);
                // The slow captain is older, so without speed (load, then last update) it would be picked.
                Captain slow = await AddCaptainAsync(testDb.Driver, "gate-qwen", DateTime.UtcNow.AddHours(-2)).ConfigureAwait(false);
                Captain fast = await AddCaptainAsync(testDb.Driver, "gate-claude", DateTime.UtcNow.AddHours(-1)).ConfigureAwait(false);
                await SeedManyAsync(testDb.Driver, slow.Id, "Worker", 2280000).ConfigureAwait(false);
                await SeedManyAsync(testDb.Driver, fast.Id, "Worker", 72000).ConfigureAwait(false);
                Mission mission = await AddMissionAsync(testDb.Driver, h.Vessel, "Worker", null).ConfigureAwait(false);

                AssertTrue(await h.Missions.TryAssignAsync(mission, h.Vessel).ConfigureAwait(false), "assigned");
                AssertEqual(fast.Id, (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.CaptainId, "the faster captain");
                ArmadaEvent? note = (await testDb.Driver.Events.EnumerateByMissionAsync(mission.Id, 50).ConfigureAwait(false)).FirstOrDefault(e => e.EventType == SpeedEvent);
                AssertNotNull(note, "the speed decision is recorded");
                AssertContains("chosen over gate-qwen: p50 1.2 min vs. 38 min for Worker", note!.Message);
            }));

            cases.Add(Case("no_statistics_keeps_legacy_order", "Without statistics, or when only some captains have them, the 1.6.0 order (load, then last update) decides and nothing is recorded", TestTags.Positive, async () =>
            {
                foreach (bool partial in new[] { false, true })
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    Harness h = await BuildAsync(testDb.Driver).ConfigureAwait(false);
                    Captain older = await AddCaptainAsync(testDb.Driver, "older", DateTime.UtcNow.AddHours(-2)).ConfigureAwait(false);
                    Captain newer = await AddCaptainAsync(testDb.Driver, "newer", DateTime.UtcNow.AddHours(-1)).ConfigureAwait(false);
                    if (partial) await SeedManyAsync(testDb.Driver, newer.Id, "Worker", 1000).ConfigureAwait(false);
                    Mission mission = await AddMissionAsync(testDb.Driver, h.Vessel, "Worker", null).ConfigureAwait(false);
                    AssertTrue(await h.Missions.TryAssignAsync(mission, h.Vessel).ConfigureAwait(false), "assigned");
                    AssertEqual(older.Id, (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.CaptainId, partial ? "partial statistics do not reorder" : "no statistics");
                    AssertFalse((await testDb.Driver.Events.EnumerateByMissionAsync(mission.Id, 50).ConfigureAwait(false)).Any(e => e.EventType == SpeedEvent), "nothing recorded");
                }
            }));

            cases.Add(Case("fastest_strategy_ranks_speed_first", "A target with the Fastest strategy puts the captain with a speed ahead of one without, which the tie-break never does", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Harness h = await BuildAsync(testDb.Driver).ConfigureAwait(false);
                Captain unknown = await AddCaptainAsync(testDb.Driver, "unmeasured", DateTime.UtcNow.AddHours(-2)).ConfigureAwait(false);
                Captain measured = await AddCaptainAsync(testDb.Driver, "measured", DateTime.UtcNow.AddHours(-1)).ConfigureAwait(false);
                await SeedManyAsync(testDb.Driver, measured.Id, "Worker", 600000).ConfigureAwait(false);
                CaptainTarget fastest = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.Fastest };
                Mission mission = await AddMissionAsync(testDb.Driver, h.Vessel, "Worker", fastest).ConfigureAwait(false);
                AssertTrue(await h.Missions.TryAssignAsync(mission, h.Vessel).ConfigureAwait(false), "assigned");
                AssertEqual(measured.Id, (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.CaptainId, "Fastest prefers the measured captain");
                ArmadaEvent? note = (await testDb.Driver.Events.EnumerateByMissionAsync(mission.Id, 50).ConfigureAwait(false)).FirstOrDefault(e => e.EventType == SpeedEvent);
                AssertNotNull(note, "recorded");
                AssertContains("vs. no data", note!.Message);
            }));

            cases.Add(Case("strict_pin_untouched", "A requested captain runs the stage even when another captain is much faster", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Harness h = await BuildAsync(testDb.Driver).ConfigureAwait(false);
                Captain slow = await AddCaptainAsync(testDb.Driver, "pinned", DateTime.UtcNow.AddHours(-1)).ConfigureAwait(false);
                Captain fast = await AddCaptainAsync(testDb.Driver, "faster", DateTime.UtcNow.AddHours(-2)).ConfigureAwait(false);
                await SeedManyAsync(testDb.Driver, slow.Id, "Worker", 3000000).ConfigureAwait(false);
                await SeedManyAsync(testDb.Driver, fast.Id, "Worker", 1000).ConfigureAwait(false);
                CaptainTarget pin = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = slow.Id, Strict = true, Strategy = CaptainSelectionStrategyEnum.Fastest };
                Mission mission = await AddMissionAsync(testDb.Driver, h.Vessel, "Worker", pin).ConfigureAwait(false);
                mission.RequestedCaptainId = slow.Id;
                mission = await testDb.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
                AssertTrue(await h.Missions.TryAssignAsync(mission, h.Vessel).ConfigureAwait(false), "assigned");
                AssertEqual(slow.Id, (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.CaptainId, "the pin wins over speed");
            }));

            cases.Add(Case("policy_fastest_and_slower_loss", "Usage selection ranks Fastest by routing order, breaks a load tie by speed, and explains a loss to a faster captain", TestTags.Positive, () =>
            {
                UsageSelectionSettings settings = new UsageSelectionSettings { Strategy = CaptainSelectionStrategyEnum.Fastest };
                List<UsageSelectionCandidate> candidates = new List<UsageSelectionCandidate>
                {
                    new UsageSelectionCandidate { CaptainId = "cpt_b", FirstAvailableRank = 1, StageP50Ms = 5000 },
                    new UsageSelectionCandidate { CaptainId = "cpt_a", FirstAvailableRank = 0, StageP50Ms = 1000 }
                };
                UsageSelectionEvaluation evaluation = UsageSelectionPolicy.Evaluate(candidates, settings, DateTime.UtcNow);
                AssertEqual("cpt_a", evaluation.SelectedCaptainId, "routing order (which Fastest already sorted)");
                AssertEqual(UsageSelectionReasonCodes.SlowerStageDuration, evaluation.Candidates.Single(c => c.Candidate.CaptainId == "cpt_b").LossReasonCode);
                AssertTrue(UsageSelectionPolicy.RanksByRoutingOrder(CaptainSelectionStrategyEnum.Fastest));
                AssertFalse(UsageSelectionPolicy.RanksByRoutingOrder(CaptainSelectionStrategyEnum.MostRemainingAllowance));

                // Under MostRemainingAllowance with no usage evidence both are Unknown; speed breaks the tie before last assignment.
                UsageSelectionSettings lowest = new UsageSelectionSettings { Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance };
                List<UsageSelectionCandidate> tied = new List<UsageSelectionCandidate>
                {
                    new UsageSelectionCandidate { CaptainId = "cpt_a", FirstAvailableRank = 0, StageP50Ms = 9000, LastAssignedUtc = DateTime.UtcNow.AddHours(-3) },
                    new UsageSelectionCandidate { CaptainId = "cpt_b", FirstAvailableRank = 1, StageP50Ms = 2000, LastAssignedUtc = DateTime.UtcNow.AddHours(-1) }
                };
                AssertEqual("cpt_b", UsageSelectionPolicy.Evaluate(tied, lowest, DateTime.UtcNow).SelectedCaptainId, "the faster captain wins the tie");
                tied[1].StageP50Ms = null;
                AssertEqual("cpt_a", UsageSelectionPolicy.Evaluate(tied, lowest, DateTime.UtcNow).SelectedCaptainId, "without speed for both, last assignment decides");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(SuiteId, "Route by speed (R17-5.17 to R17-5.21)", cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName,
                executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }

        private static List<StageDurationSample> Durations(string captainId, string employee, params long[] durations)
        {
            return durations.Select(d => new StageDurationSample { CaptainId = captainId, EmployeeName = employee, DurationMs = d }).ToList();
        }

        private static StageDurationObservation Find(StageSpeedReport report, string captainId, string employee)
        {
            return report.Captains.Single(c => c.CaptainId == captainId).Employees.Single(p => String.Equals(p.EmployeeName, employee, StringComparison.OrdinalIgnoreCase));
        }

        private static async Task SeedAsync(DatabaseDriver db, string captainId, string employee, long durationMs, DateTime endedUtc,
            StageDispositionEnum disposition = StageDispositionEnum.Completed, bool evaluation = false, string? tenantId = null)
        {
            StageOutcome outcome = new StageOutcome
            {
                TenantId = tenantId,
                MissionId = "msn_speed_" + Guid.NewGuid().ToString("N").Substring(0, 12),
                CaptainId = captainId,
                EmployeeName = employee,
                Disposition = disposition,
                IsEvaluation = evaluation,
                StartedUtc = endedUtc.AddMilliseconds(-durationMs),
                EndedUtc = endedUtc,
                DurationMs = durationMs
            };
            await db.StageOutcomes.CreateAsync(outcome).ConfigureAwait(false);
        }

        private static async Task SeedManyAsync(DatabaseDriver db, string captainId, string employee, long durationMs)
        {
            DateTime now = DateTime.UtcNow;
            for (int i = 0; i < StageSpeedService.MinimumSamples; i++)
                await SeedAsync(db, captainId, employee, durationMs, now.AddMinutes(-i - 1)).ConfigureAwait(false);
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static async Task<Harness> BuildAsync(DatabaseDriver db)
        {
            LoggingModule logging = Quiet();
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_speed_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_speed_repos_" + Guid.NewGuid().ToString("N"));
            DirCreatingGitService git = new DirCreatingGitService();
            IDockService docks = new DockService(logging, db, settings, git);
            CaptainService captains = new CaptainService(logging, db, settings, git, docks);
            MissionService missions = new MissionService(logging, db, settings, docks, captains, git: git);
            int nextPid = 7000;
            captains.OnLaunchAgent = (_, _, _) => Task.FromResult(++nextPid);
            missions.OnGetMissionOutput = _ => "output";
            Vessel vessel = new Vessel("speed-vessel", "https://github.com/test/repo.git");
            vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_speed_bare_" + Guid.NewGuid().ToString("N"));
            vessel.WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_speed_work_" + Guid.NewGuid().ToString("N"));
            vessel.DefaultBranch = "main";
            vessel = await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);
            return new Harness { Missions = missions, Vessel = vessel };
        }

        private static async Task<Captain> AddCaptainAsync(DatabaseDriver db, string name, DateTime lastUpdateUtc)
        {
            Captain captain = await db.Captains.CreateAsync(new Captain(name) { State = CaptainStateEnum.Idle, Model = "model-" + name }).ConfigureAwait(false);
            captain.LastUpdateUtc = lastUpdateUtc;
            return await db.Captains.UpdateAsync(captain).ConfigureAwait(false);
        }

        private static async Task<Mission> AddMissionAsync(DatabaseDriver db, Vessel vessel, string employee, CaptainTarget? target)
        {
            Mission mission = new Mission("speed " + employee, "route by speed");
            mission.VesselId = vessel.Id;
            mission.EmployeeName = employee;
            mission.CaptainTarget = target;
            mission.Status = MissionStatusEnum.Pending;
            return await db.Missions.CreateAsync(mission).ConfigureAwait(false);
        }

        #endregion

        #region Private-Types

        private sealed class Harness
        {
            public MissionService Missions { get; set; } = null!;

            public Vessel Vessel { get; set; } = null!;
        }

        #endregion
    }
}
