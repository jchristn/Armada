namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An Admiral that stops between a finished run and the end of its checks never lets the work pass without them.
    /// </summary>
    public sealed class InterruptedCompletionSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.InterruptedCompletion";

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rejected_work_does_not_land", "The work of a Judge that rejected it is not landed after a restart cut its completion off", RejectedAsync),
                Case("passed_work_lands", "The work of a Judge that passed it lands after that restart", PassedAsync),
                Case("review_gate_holds", "A stage that a person reviews waits for the person after that restart, and is not handed on", ReviewGateAsync),
                Case("gives_up", "Checks that are cut off again and again fail the mission instead of landing it", GivesUpAsync),
                Case("approved_judge_is_handed_on", "A stage that a person approved over its verdict is handed on when the Admiral stopped before the handoff", ApprovedAsync),
                Case("frozen_merge_queue_landing", "A merge queue landing that a freeze holds stays WorkProduced", FrozenAsync),
                Case("manual_mode_changed_during_checks", "Work produced under None is not landed when the mode changes while its checks run", ChangedDuringChecksAsync),
                Case("manual_approved_by_timer", "An expired approval timer does not land work produced under None", () => ApprovalAsync(false)),
                Case("manual_approved_by_person", "The approval of a person lands work produced under None", () => ApprovalAsync(true))
            };
            foreach (string source in new[] { "voyage", "vessel", "server" })
            foreach (LandingModeEnum mode in new[] { LandingModeEnum.MergeAndPush, LandingModeEnum.MergeQueue })
            foreach (bool interrupted in new[] { false, true })
            {
                cases.Add(Case("manual_" + source + "_" + mode + "_" + interrupted,
                    "Manual work stays parked after changing " + source + " to " + mode + ", interrupted=" + interrupted,
                    () => ParkedAsync(source, mode, interrupted)));
            }
            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Interrupted completions", cases: cases);
        }

        private static async Task ParkedAsync(string source, LandingModeEnum mode, bool interrupted)
        {
            using Rig rig = await Rig.CreateAsync("Worker", "Done.");
            await rig.SetModeAsync(source, LandingModeEnum.None);
            // Exercise both a recorded unverified check and completion with no mechanical check event.
            if (!interrupted)
                await rig.Db.Events.CreateAsync(StageCheckEvents.Build(rig.Stage, rig.Captain,
                    new StageCheckResult { Status = StageCheckStatusEnum.CouldNotRun }));
            if (interrupted) await rig.CrashAsync();
            else await rig.Missions.HandleCompletionAsync(rig.Captain, rig.Stage.Id);
            AssertEqual(MissionStatusEnum.WorkProduced, (await rig.ReadAsync(rig.Stage)).Status);
            AssertTrue(await ParkedWork.IsParkedAsync(rig.Db, await rig.ReadAsync(rig.Stage)), "marked");
            AssertEqual(1, (await rig.Db.Events.EnumerateByMissionAsync(rig.Stage.Id)).Count(e => e.EventType == StageCheckEvents.EventType), "no invented or repeated check");
            AssertEqual(interrupted ? 0 : 1, rig.Landed.Count, "under None the handler still runs, to tell the clients");
            rig.Landed.Clear();
            await rig.SetModeAsync(source, mode);
            for (int pass = 0; pass < 3; pass++)
            {
                rig.Restart();
                await rig.HealthAsync();
                Mission stored = await rig.ReadAsync(rig.Stage);
                AssertEqual(MissionStatusEnum.WorkProduced, stored.Status, "still parked after restart/pass " + pass);
                AssertEqual(0, stored.AdmiralRestartRecoveries, "no recovery allowance spent");
                AssertEqual(0, rig.Landed.Count, "no automatic landing callback");
                AssertEqual(0, (await rig.Db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = stored.Id })).Objects.Count, "no queue entry");
            }
            AssertFalse(await rig.IsOpenAsync(), "completion checks finished");
        }

        private static async Task ChangedDuringChecksAsync()
        {
            using Rig rig = await Rig.CreateAsync("Worker", "Done.");
            await rig.SetModeAsync("voyage", LandingModeEnum.None);
            rig.Missions.OnGetMissionOutput = id =>
            {
                rig.SetModeAsync("voyage", LandingModeEnum.MergeQueue).GetAwaiter().GetResult();
                return null!;
            };
            await rig.Missions.HandleCompletionAsync(rig.Captain, rig.Stage.Id);
            AssertEqual(MissionStatusEnum.WorkProduced, (await rig.ReadAsync(rig.Stage)).Status, "neither landed nor failed for a missing queue entry");
            AssertEqual(0, rig.Landed.Count);
        }

        private static async Task ApprovalAsync(bool byPerson)
        {
            using Rig rig = await Rig.CreateAsync("Worker", "Done.", requiresReview: true);
            await rig.SetModeAsync("voyage", LandingModeEnum.None);
            await rig.Missions.HandleCompletionAsync(rig.Captain, rig.Stage.Id);
            AssertEqual(MissionStatusEnum.Review, (await rig.ReadAsync(rig.Stage)).Status);
            await rig.SetModeAsync("voyage", LandingModeEnum.MergeAndPush);
            await rig.Missions.ApproveReviewAsync(rig.Stage.Id, byPerson ? "usr_reviewer" : null);
            AssertEqual(byPerson ? MissionStatusEnum.Complete : MissionStatusEnum.WorkProduced, (await rig.ReadAsync(rig.Stage)).Status);
            AssertEqual(byPerson ? 1 : 0, rig.Landed.Count);
        }

        private static async Task RejectedAsync()
        {
            using Rig rig = await Rig.CreateAsync("Judge", "[ARMADA:VERDICT] FAIL\n\n## Affected Case\nsrc/a.cs:12 accepts empty input.");
            await rig.CrashAsync();
            await rig.HealthAsync();
            AssertEqual(0, rig.Landed.Count, "nothing landed");
            MissionStatusEnum status = (await rig.ReadAsync(rig.Stage)).Status;
            AssertTrue(status == MissionStatusEnum.Failed || status == MissionStatusEnum.Pending, "its verdict was read: " + status);
        }

        private static async Task PassedAsync()
        {
            using Rig rig = await Rig.CreateAsync("Worker", "Done.");
            await rig.CrashAsync();
            await rig.HealthAsync();
            AssertEqual(1, rig.Landed.Count, "it landed once");
            AssertFalse(await rig.IsOpenAsync(), "its checks are over");
        }

        private static async Task ReviewGateAsync()
        {
            using Rig rig = await Rig.CreateAsync("Worker", "Done.", requiresReview: true, followed: true);
            await rig.CrashAsync();
            await rig.HealthAsync();
            AssertEqual(MissionStatusEnum.Review, (await rig.ReadAsync(rig.Stage)).Status);
            AssertNull((await rig.ReadAsync(rig.Next!)).BranchName, "the next stage has no branch yet");
        }

        private static async Task GivesUpAsync()
        {
            using Rig rig = await Rig.CreateAsync("Worker", "Done.");
            await rig.CrashAsync();
            for (int i = 0; i < InterruptedCompletions.MaxResumptions; i++)
            {
                rig.BreakDiff = true;
                await rig.Missions.ResumeInterruptedCompletionsAsync();
                AssertTrue(await rig.IsOpenAsync());
            }

            await rig.Missions.ResumeInterruptedCompletionsAsync();
            Mission stage = await rig.ReadAsync(rig.Stage);
            AssertEqual(MissionStatusEnum.Failed, stage.Status);
            AssertContains("cut off 4 times", stage.FailureReason ?? "");
            AssertEqual(0, rig.Landed.Count);
        }

        private static async Task ApprovedAsync()
        {
            using Rig rig = await Rig.CreateAsync("Judge", "[ARMADA:VERDICT] FAIL\n\n## Affected Case\nsrc/a.cs:12 accepts empty input.", requiresReview: true, followed: true);
            await rig.Missions.HandleCompletionAsync(rig.Captain, rig.Stage.Id);
            AssertEqual(MissionStatusEnum.Review, (await rig.ReadAsync(rig.Stage)).Status);
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.HandoffPlanned, () => rig.Missions.ApproveReviewAsync(rig.Stage.Id, "usr_a")));
            rig.Restart();
            await rig.HealthAsync();
            AssertEqual(rig.Stage.BranchName, (await rig.ReadAsync(rig.Next!)).BranchName, "the person decided, so the next stage gets the work");
        }

        private static async Task FrozenAsync()
        {
            using Rig rig = await Rig.CreateAsync("Worker", "Done.", mode: LandingModeEnum.MergeQueue);
            rig.HoldLanding = true;
            await rig.Missions.HandleCompletionAsync(rig.Captain, rig.Stage.Id);
            AssertEqual(1, rig.Landed.Count, "the landing was asked for");
            AssertEqual(MissionStatusEnum.WorkProduced, (await rig.ReadAsync(rig.Stage)).Status, "and waits for the release");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => body(), tags: new List<string> { TestTags.Reliability });
        }

        private sealed class Rig : IDisposable
        {
            private readonly LoggingModule _Logging = LocalLogging.Create(true);
            private TestDatabase _Test = null!;
            private ArmadaSettings _Settings = null!;
            private AdmiralService _Admiral = null!;

            internal DatabaseDriver Db => _Test.Driver;

            internal MissionService Missions { get; private set; } = null!;

            internal Captain Captain { get; private set; } = null!;

            internal Mission Stage { get; private set; } = null!;

            internal Mission? Next { get; private set; } = null;

            internal List<string> Landed { get; } = new List<string>();

            internal bool HoldLanding { get; set; } = false;

            internal bool BreakDiff { get; set; } = false;

            internal static async Task<Rig> CreateAsync(string employee, string output, bool requiresReview = false, bool followed = false, LandingModeEnum mode = LandingModeEnum.MergeAndPush)
            {
                Rig rig = new Rig { _Test = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false) };
                rig._Logging.Settings.EnableConsole = false;
                rig._Settings = new ArmadaSettings
                {
                    DocksDirectory = TestTemp.NewDirectory("cut_docks"), ReposDirectory = TestTemp.NewDirectory("cut_repos"), LogDirectory = TestTemp.NewDirectory("cut_logs"), LandingMode = mode
                };
                rig.Restart();
                DatabaseDriver db = rig.Db;
                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("cut-vessel", "https://github.com/test/repo.git") { DefaultBranch = "main" }).ConfigureAwait(false);
                rig.Captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("cut") { State = CaptainStateEnum.Working }).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("cut") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                Mission stage = await db.Missions.CreateAsync(new Mission("Stage", "Do it")
                {
                    VesselId = vessel.Id, VoyageId = voyage.Id, EmployeeName = employee, Status = MissionStatusEnum.InProgress, CaptainId = rig.Captain.Id, BranchName = "armada/cut",
                    RequiresReview = requiresReview, AgentOutput = output, DiffSnapshot = "diff --git a/a.cs b/a.cs\n+x"
                }).ConfigureAwait(false);
                Dock dock = new Dock(vessel.Id) { CaptainId = rig.Captain.Id, BranchName = stage.BranchName, Active = true, WorktreePath = Path.Combine(rig._Settings.DocksDirectory, vessel.Name, stage.Id) };
                Directory.CreateDirectory(dock.WorktreePath);
                stage.DockId = (await db.Docks.CreateAsync(dock).ConfigureAwait(false)).Id;
                await db.Missions.UpdateAsync(stage).ConfigureAwait(false);
                rig.Stage = stage;
                rig.Captain.Assignment = stage;
                await CaptainAssignmentFixture.UpdateAsync(db, rig.Captain).ConfigureAwait(false);
                if (followed) rig.Next = await db.Missions.CreateAsync(new Mission("Next", "Go on") { VesselId = vessel.Id, VoyageId = voyage.Id, EmployeeName = "Worker", DependsOnMissionId = stage.Id }).ConfigureAwait(false);
                return rig;
            }

            internal async Task SetModeAsync(string source, LandingModeEnum mode)
            {
                if (source == "server") _Settings.LandingMode = mode;
                else if (source == "vessel")
                {
                    Vessel vessel = (await Db.Vessels.ReadAsync(Stage.VesselId!))!;
                    vessel.LandingMode = mode;
                    await Db.Vessels.UpdateAsync(vessel);
                }
                else
                {
                    Voyage voyage = (await Db.Voyages.ReadAsync(Stage.VoyageId!))!;
                    voyage.LandingMode = mode;
                    await Db.Voyages.UpdateAsync(voyage);
                }
            }

            internal void Restart()
            {
                StubGitService git = new StubGitService { HeadCommitResult = "6666666666666666666666666666666666666666" };
                DockService docks = new DockService(_Logging, Db, _Settings, git);
                CaptainService captains = new CaptainService(_Logging, Db, _Settings, git, docks);
                Missions = new MissionService(_Logging, Db, _Settings, docks, captains, git: git);
                Missions.OnMissionComplete = async (mission, dock) =>
                {
                    Landed.Add(mission.Id);
                    if (HoldLanding) await new RecoveryStateStore(Db).SaveAsync(LandingHolds.StateKind, mission.Id, new LandingHold { FreezeId = "frz_a" }, DateTime.UtcNow.AddDays(1)).ConfigureAwait(false);
                    else if (EffectiveLanding.Configured(await Db.Voyages.ReadAsync(Stage.VoyageId!).ConfigureAwait(false), await Db.Vessels.ReadAsync(Stage.VesselId!).ConfigureAwait(false), _Settings) != LandingModeEnum.None)
                        await Missions.Transitions.TryTransitionAsync((await Db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Complete, null).ConfigureAwait(false);
                };
                Missions.OnGetMissionOutput = id => BreakDiff ? throw new InvalidOperationException("cut off") : null!;
                TestLandingHost landing = new TestLandingHost { ResumeLanding = (id, token) => { Landed.Add(id); return Task.FromResult(true); } };
                _Admiral = new AdmiralService(_Logging, Db, _Settings, captains, Missions, new VoyageService(_Logging, Db), docks, hosts: new AdmiralHosts { Landing = landing });
            }

            internal async Task CrashAsync()
            {
                AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.CompletionRecorded, () => Missions.HandleCompletionAsync(Captain, Stage.Id)).ConfigureAwait(false));
                AssertEqual(MissionStatusEnum.WorkProduced, (await ReadAsync(Stage).ConfigureAwait(false)).Status);
                await Db.Events.CreateAsync(StageCheckEvents.Build(Stage, Captain, new StageCheckResult { Status = StageCheckStatusEnum.Passed, CheckedUtc = DateTime.UtcNow })).ConfigureAwait(false);
                Restart();
            }

            // The recoveries of one health pass, when the mission has rested for ten minutes.
            internal async Task HealthAsync()
            {
                await _Admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), default).ConfigureAwait(false);
                await Missions.RecoverDanglingHandoffsAsync().ConfigureAwait(false);
                await Missions.ResumeInterruptedCompletionsAsync().ConfigureAwait(false);
                await Missions.RecoverDanglingHandoffsAsync().ConfigureAwait(false);
            }

            internal async Task<Mission> ReadAsync(Mission mission)
            {
                return (await Db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
            }

            internal async Task<bool> IsOpenAsync()
            {
                return await Db.RecoveryState.ReadAsync(RecoveryStateKinds.Completion, Stage.Id).ConfigureAwait(false) != null;
            }

            public void Dispose()
            {
                _Test.Dispose();
            }
        }
    }
}
