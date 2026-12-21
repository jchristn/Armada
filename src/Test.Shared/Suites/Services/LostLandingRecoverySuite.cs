namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-2.3 and R17-2.8: a landing lost to an Admiral restart is decided by the recovery owner in every publishing
    /// mode. It resumes in MergeAndPush, LocalMerge and PullRequest and is enqueued again in MergeQueue, spending the
    /// restart allowance; a resume that opens a pull request counts as run; a cancelled merge entry does not strand the
    /// mission; and a used-up restart allowance holds the work for a person with a reason naming the cause.
    /// </summary>
    public sealed class LostLandingRecoverySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.LostLandingRecovery";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            foreach (LandingModeEnum landingMode in new[] { LandingModeEnum.MergeAndPush, LandingModeEnum.LocalMerge, LandingModeEnum.PullRequest, LandingModeEnum.MergeQueue })
            {
                LandingModeEnum mode = landingMode;
                foreach (bool asked in new[] { false, true })
                {
                    cases.Add(CaseAsync("lost_landing_resumes_" + mode + "_asked_" + asked, "A " + mode + " landing lost to a restart runs again (parked before a person asked for it=" + asked + ")", async ct =>
                    {
                        using LostLandingScenario s = await LostLandingScenario.CreateAsync(mode, asked: asked).ConfigureAwait(false);
                        await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);

                        Mission stored = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                        AssertEqual(1, stored.AdmiralRestartRecoveries, "one restart spent");
                        if (mode == LandingModeEnum.MergeQueue)
                        {
                            EnumerationResult<MergeEntry> entries = await s.Db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = s.Mission.Id }, ct).ConfigureAwait(false);
                            AssertEqual(1, entries.Objects.Count, "enqueued again");
                            AssertEqual(MissionStatusEnum.WorkProduced, stored.Status, "waits on its entry");
                        }
                        else
                        {
                            AssertEqual(1, s.Resumed.Count, "the landing ran again");
                            AssertEqual(mode == LandingModeEnum.PullRequest ? MissionStatusEnum.PullRequestOpen : MissionStatusEnum.Complete, stored.Status,
                                "the landing's own outcome stands, never LandingFailed");
                        }
                    }));
                }
            }

            cases.Add(CaseAsync("manual_work_ignores_cancelled_entry", "A prior cancelled queue entry cannot fail newly parked manual work", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.MergeQueue).ConfigureAwait(false);
                await ParkedWork.RecordAsync(s.Db, s.Mission.Id, LandingModeEnum.None, ct).ConfigureAwait(false);
                await s.Db.MergeEntries.CreateAsync(new MergeEntry("armada/lost", "main")
                    { MissionId = s.Mission.Id, VesselId = s.Mission.VesselId, Status = MergeStatusEnum.Cancelled }, ct).ConfigureAwait(false);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                Mission stored = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.WorkProduced, stored.Status);
                AssertEqual(0, stored.AdmiralRestartRecoveries);
                AssertEqual(0, s.Resumed.Count);
                AssertEqual(1, (await s.Db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = stored.Id }, ct).ConfigureAwait(false)).Objects.Count);
            }));

            cases.Add(CaseAsync("parked_mark_ends_with_the_mission", "The mark of parked work is kept while the work waits and deleted once the mission is Complete, Cancelled or gone", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                await ParkedWork.RecordAsync(s.Db, s.Mission.Id, LandingModeEnum.None, ct).ConfigureAwait(false);
                await ParkedWork.RecordAsync(s.Db, "msn_gone", LandingModeEnum.None, ct).ConfigureAwait(false);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                AssertEqual(1, (await s.Db.RecoveryState.EnumerateAsync(RecoveryStateKinds.ParkedWork, ct).ConfigureAwait(false)).Count, "only the waiting work keeps its mark");
                Mission stored = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertTrue(await ParkedWork.IsParkedAsync(s.Db, stored, ct).ConfigureAwait(false));
                stored.Status = MissionStatusEnum.Complete;
                await s.Db.Missions.UpdateAsync(stored, ct).ConfigureAwait(false);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                AssertEqual(0, (await s.Db.RecoveryState.EnumerateAsync(RecoveryStateKinds.ParkedWork, ct).ConfigureAwait(false)).Count);
            }));

            cases.Add(CaseAsync("running_landing_is_not_lost", "A landing that runs longer than five minutes is not taken for lost", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                s.Landing.Running.Add(s.Mission.Id);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                AssertEqual(0, s.Resumed.Count, "it runs once");
                AssertEqual(0, (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!.AdmiralRestartRecoveries, "nothing spent");
            }));

            cases.Add(CaseAsync("every_pull_request_is_checked", "More than ten pull requests that stay open are all checked in turn", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.PullRequest).ConfigureAwait(false);
                for (int i = 0; i < 25; i++)
                    await s.Db.Missions.CreateAsync(new Mission("open " + i) { VesselId = s.Mission.VesselId, Status = MissionStatusEnum.PullRequestOpen, PrUrl = "https://example.invalid/pulls/" + i }, ct).ConfigureAwait(false);
                List<string> asked = new List<string>();
                s.Landing.ReconcilePullRequest = mission => { asked.Add(mission.Id); return Task.FromResult(false); };
                for (int i = 0; i < 3; i++) await s.Admiral.Recovery.ReconcilePullRequestMissionsAsync(ct).ConfigureAwait(false);
                AssertEqual(25, asked.Distinct().Count());
                AssertEqual(30, asked.Count, "ten in each cycle");
            }));

            cases.Add(CaseAsync("cancelled_merge_stays_cancelled", "A MergeQueue mission whose entry was cancelled is not enqueued again; its work waits for a person", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.MergeQueue).ConfigureAwait(false);
                await s.Db.MergeEntries.CreateAsync(new MergeEntry("armada/lost", "main") { MissionId = s.Mission.Id, VesselId = s.Mission.VesselId, Status = MergeStatusEnum.Cancelled }, ct).ConfigureAwait(false);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                EnumerationResult<MergeEntry> entries = await s.Db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = s.Mission.Id }, ct).ConfigureAwait(false);
                AssertEqual(0, entries.Objects.Count(e => e.Status == MergeStatusEnum.Queued), "a cancel is an answer");
                Mission held = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.LandingFailed, held.Status);
                AssertEqual(MissionFailureKindEnum.OperatorAction, held.FailureKind);
                AssertContains("retry the landing", held.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("failed_merge_entry_is_enqueued_again", "A MergeQueue mission whose only entry failed without a word to the mission is enqueued again", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.MergeQueue).ConfigureAwait(false);
                await s.Db.MergeEntries.CreateAsync(new MergeEntry("armada/lost", "main") { MissionId = s.Mission.Id, VesselId = s.Mission.VesselId, Status = MergeStatusEnum.Failed }, ct).ConfigureAwait(false);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                EnumerationResult<MergeEntry> entries = await s.Db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = s.Mission.Id }, ct).ConfigureAwait(false);
                AssertEqual(1, entries.Objects.Count(e => e.Status == MergeStatusEnum.Queued), "a new queued entry");
            }));

            cases.Add(CaseAsync("live_merge_entry_is_left_alone", "A MergeQueue mission with a live entry is not enqueued twice", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.MergeQueue).ConfigureAwait(false);
                await s.Db.MergeEntries.CreateAsync(new MergeEntry("armada/lost", "main") { MissionId = s.Mission.Id, VesselId = s.Mission.VesselId, Status = MergeStatusEnum.Testing }, ct).ConfigureAwait(false);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                EnumerationResult<MergeEntry> entries = await s.Db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = s.Mission.Id }, ct).ConfigureAwait(false);
                AssertEqual(1, entries.Objects.Count, "still one entry");
                AssertEqual(0, (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!.AdmiralRestartRecoveries, "nothing spent");
            }));

            cases.Add(CaseAsync("restart_allowance_used_up_holds_the_work", "With the restart allowance used up the lost landing is held for a person with a reason naming Admiral restarts", async ct =>
            {
                using LostLandingScenario s = await LostLandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, restartsUsed: 5).ConfigureAwait(false);
                await s.Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                Mission stored = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertEqual(0, s.Resumed.Count, "not run again");
                AssertEqual(MissionStatusEnum.LandingFailed, stored.Status, "held: the branch is kept and flagged");
                AssertContains("MergeAndPush landing did not finish and was not run again: Admiral restarts used up (5 of 5)", stored.FailureReason ?? "");
                AssertEqual(1, (await s.Db.Events.EnumerateByMissionAsync(s.Mission.Id).ConfigureAwait(false)).Count(e => e.EventType == "mission.landing_handoff_missing"));
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Lost landing recovery", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: body,
                tags: new List<string> { TestTags.Reliability });
        }

        #endregion

        #region Private-Types

        private sealed class LostLandingScenario : IDisposable
        {
            public TestDatabase Database { get; private set; } = null!;

            public DatabaseDriver Db => Database.Driver;

            public AdmiralService Admiral { get; private set; } = null!;

            public Mission Mission { get; private set; } = null!;

            public TestLandingHost Landing { get; private set; } = null!;

            public List<string> Resumed { get; } = new List<string>();

            public static async Task<LostLandingScenario> CreateAsync(LandingModeEnum mode, int restartsUsed = 0, bool asked = false)
            {
                LostLandingScenario s = new LostLandingScenario();
                s.Database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings { LandingMode = mode };
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, s.Db, settings, git);
                CaptainService captains = new CaptainService(logging, s.Db, settings, git, docks);
                MissionService missions = new MissionService(logging, s.Db, settings, docks, captains);
                DatabaseDriver db = s.Db;
                // The landing host stands in for MissionLandingHandler: a PullRequest landing opens a pull request (and
                // reports false, as LandingService does for anything short of Complete); the others complete.
                TestLandingHost landing = new TestLandingHost
                {
                    ResumeLanding = async (id, token) =>
                    {
                        s.Resumed.Add(id);
                        Mission m = (await db.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
                        m.Status = mode == LandingModeEnum.PullRequest ? MissionStatusEnum.PullRequestOpen : MissionStatusEnum.Complete;
                        await db.Missions.UpdateAsync(m, token).ConfigureAwait(false);
                        return mode != LandingModeEnum.PullRequest;
                    }
                };
                s.Landing = landing;
                s.Admiral = new AdmiralService(logging, s.Db, settings, captains, missions, new VoyageService(logging, s.Db), docks,
                    hosts: new AdmiralHosts { Landing = landing });
                Vessel vessel = await s.Db.Vessels.CreateAsync(new Vessel("lost-" + mode, "https://example.invalid/repo.git") { LandingMode = mode }).ConfigureAwait(false);
                s.Mission = await s.Db.Missions.CreateAsync(new Mission("lost " + mode)
                {
                    VesselId = vessel.Id, Status = MissionStatusEnum.WorkProduced, BranchName = "armada/lost", EmployeeName = "Worker",
                    AdmiralRestartRecoveries = restartsUsed, LastUpdateUtc = DateTime.UtcNow.AddMinutes(-10)
                }).ConfigureAwait(false);
                await s.Db.Events.CreateAsync(StageCheckEvents.Build(s.Mission, new Captain("check", AgentRuntimeEnum.Mux),
                    new StageCheckResult { Status = StageCheckStatusEnum.Passed, CheckedUtc = DateTime.UtcNow })).ConfigureAwait(false);
                if (asked)
                {
                    await ParkedWork.RecordAsync(s.Db, s.Mission.Id, LandingModeEnum.None).ConfigureAwait(false);
                    await ParkedWork.RecordAsync(s.Db, s.Mission.Id, mode).ConfigureAwait(false);
                }
                return s;
            }

            public void Dispose()
            {
                Database?.Dispose();
            }
        }

        #endregion
    }
}
