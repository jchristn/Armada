namespace Test.Shared.Suites.Services
{
    using System.Linq;
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server;
    using Microsoft.Data.Sqlite;
    using Npgsql;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for captain auto-recovery behavior in <see cref="CaptainService"/>. Cases cover
    /// recovery relaunch failure marking the mission failed, missing recovery prerequisites failing
    /// the mission, cancelled-voyage recovery skipping, and a healthy worktree relaunch that avoids
    /// destructive repair. Each case builds a fresh SQLite store and stubs the git and dock services.
    /// </summary>
    public sealed class CaptainServiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.CaptainService";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Captain Service suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(CaseAsync("recovery_refuses_retired_assignment", "A late recovery cannot relaunch an assignment now owned by another captain", TestTags.Positive, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync();
                CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), new StubGitService(), new StubDockService());
                int launches = 0; service.OnLaunchAgent = (_, _, _) => { launches++; return Task.FromResult(123); };
                Captain oldOwner = await db.Driver.Captains.CreateAsync(new Captain("old owner"));
                Captain newOwner = await db.Driver.Captains.CreateAsync(new Captain("new owner"));
                Mission mission = await db.Driver.Missions.CreateAsync(new Mission("reassigned"));
                AssertTrue(await db.Driver.Captains.TryClaimAsync(oldOwner.Id, mission.Id, null));
                Captain stale = (await db.Driver.Captains.ReadAsync(oldOwner.Id))!.ForMission((await db.Driver.Missions.ReadAsync(mission.Id))!);
                AssertTrue(await db.Driver.Captains.TryReleaseFromMissionAsync(oldOwner.Id, mission.Id));
                mission.Status=MissionStatusEnum.Pending; mission.CaptainId=null;
                await db.Driver.Missions.UpdateAsync(mission);
                AssertTrue(await db.Driver.Captains.TryClaimAsync(newOwner.Id, mission.Id, null));
                AssertTrue(await db.Driver.Captains.TrySetProcessAsync(newOwner.Id, mission.Id, 7654));
                await service.TryRecoverAsync(stale);
                AssertEqual(0, launches);
                Mission retained = (await db.Driver.Missions.ReadAsync(mission.Id))!;
                AssertEqual(newOwner.Id, retained.CaptainId); AssertEqual(7654, retained.ProcessId);
                AssertEqual(0, retained.StallRecoveryAttempts);
            }));

            cases.Add(CaseAsync("inactive_recovery_preserves_held_work", "Recovery rechecks Active and preserves held work without launching or spending attempts", TestTags.Positive, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync();
                CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), new StubGitService(), new StubDockService());
                int launches = 0;
                service.OnLaunchAgent = (c, m, d) => { launches++; return Task.FromResult(123); };
                Mission mission = await db.Driver.Missions.CreateAsync(new Mission("held inactive") { Status = MissionStatusEnum.InProgress });
                Captain stale = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("held inactive") { State = CaptainStateEnum.Working, Assignment = new Mission { Id = mission.Id }});
                Captain disabled = (await db.Driver.Captains.ReadAsync(stale.Id))!;
                disabled.Active = false;
                await CaptainAssignmentFixture.UpdateAsync(db.Driver, disabled, updateActive: true);
                await service.TryRecoverAsync(stale);
                AssertEqual(0, launches);
                Captain stored = (await db.Driver.Captains.ReadAsync(stale.Id))!;
                AssertFalse(stored.Active);
                AssertEqual(0, stored.RecoveryAttempts);
                AssertEqual(CaptainStateEnum.Working, stored.State);
                AssertEqual(mission.Id, stored.ActiveMissionIds.SingleOrDefault());
                AssertEqual(MissionStatusEnum.InProgress, (await db.Driver.Missions.ReadAsync(mission.Id))!.Status);
            }));


            cases.Add(CaseAsync("recovery_without_dock_requeues", "A mission that works in a scratch workspace has no dock to relaunch in: its recovery goes through Pending and does not fail it", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync();
                CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), new StubGitService(), new StubDockService());
                Mission mission = await db.Driver.Missions.CreateAsync(new Mission("scratch") { Status = MissionStatusEnum.InProgress, WorkspaceKind = WorkspaceKindEnum.Scratch, ProcessId = 4545 });
                Captain captain = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("scratch") { State = CaptainStateEnum.Working, Assignment = new Mission { Id = mission.Id }});
                mission.CaptainId = captain.Id;
                await db.Driver.Missions.UpdateAsync(mission);

                await service.TryRecoverAsync((await db.Driver.Captains.ReadAsync(captain.Id))!.ForMission(mission), RecoveryCauseEnum.ModelTimeout);
                Mission stored = (await db.Driver.Missions.ReadAsync(mission.Id))!;
                AssertEqual(MissionStatusEnum.Pending, stored.Status, stored.FailureReason ?? "");
                AssertNull(stored.CaptainId);
                AssertEqual(1, stored.StallRecoveryAttempts, "the attempt is spent");
                AssertEqual(CaptainStateEnum.Idle, (await db.Driver.Captains.ReadAsync(captain.Id))!.State);
            }));

            cases.Add(CaseAsync("recall_unconfirmed_stop_preserves_assignment", "Recall cannot release a captain or reclaim a dock after its stop failed", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StubDockService docks = new StubDockService();
                CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), new StubGitService(), docks);
                Mission mission = await db.Driver.Missions.CreateAsync(new Mission("held recall") { Status = MissionStatusEnum.InProgress, ProcessId = 9191 }).ConfigureAwait(false);
                Captain captain = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("held recall")
                {
                    State = CaptainStateEnum.Working, ProcessId = 9191, Assignment = new Mission { Id = mission.Id, DockId = "dck_still_owned" }}).ConfigureAwait(false);
                service.OnStopAgent = _ => throw new TimeoutException("No owner exit confirmation");
                bool refused = false;
                try { await service.RecallAsync(captain.Id).ConfigureAwait(false); } catch (InvalidOperationException) { refused = true; }
                AssertTrue(refused);
                Captain current = (await db.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!;
                Mission active = (await db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertEqual(CaptainStateEnum.Stopping, current.State);
                AssertEqual(mission.Id, current.ActiveMissionIds.SingleOrDefault());
                AssertNull(current.ProcessId);
                AssertEqual((int?)9191, active.ProcessId);
                AssertEqual(MissionStatusEnum.InProgress, active.Status);
                AssertEqual((int?)9191, active.ProcessId);
                AssertEqual(0, docks.ReclaimCalls);
            }));

            cases.Add(CaseAsync("recovery_launch_failure_marks_mission_failed", "Recovery launch failure marks mission failed instead of leaving it in progress", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    StubGitService git = new StubGitService { IsRepositoryResult = true };
                    StubDockService docks = new StubDockService();
                    CaptainService captainService = new CaptainService(logging, testDb.Driver, settings, git, docks);
                    captainService.OnLaunchAgent = (Captain captain, Mission mission, Dock dock) =>
                    {
                        throw new InvalidOperationException("synthetic relaunch failure");
                    };

                    Vessel vessel = new Vessel("recover-vessel", "https://github.com/test/repo.git");
                    vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                    Captain captain = new Captain("recover-captain");
                    captain.State = CaptainStateEnum.Working;
                    captain.Assignment = new Mission { Id = "msn_recover_test" };
                    captain.Assignment ??= new Mission("fixture assignment"); captain.Assignment.DockId = "dck_recover_test";
                    captain.RecoveryAttempts = 0;
                    captain = await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);

                    Mission mission = new Mission("Recover Mission");
                    mission.Id = "msn_recover_test";
                    mission.VesselId = vessel.Id;
                    mission.CaptainId = captain.Id;
                    mission.DockId = "dck_recover_test";
                    mission.Status = MissionStatusEnum.InProgress;
                    mission.ProcessId = 4444;
                    mission = await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    Dock dock = new Dock(vessel.Id);
                    dock.Id = "dck_recover_test";
                    dock.CaptainId = captain.Id;
                    dock.WorktreePath = Path.Combine(Path.GetTempPath(), "armada_test_recover_" + Guid.NewGuid().ToString("N"));
                    dock.Active = true;
                    await testDb.Driver.Docks.CreateAsync(dock).ConfigureAwait(false);

                    await captainService.TryRecoverAsync(captain).ConfigureAwait(false);

                    Mission? updatedMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    Captain? updatedCaptain = await testDb.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false);

                    AssertNotNull(updatedMission, "Mission should still exist");
                    AssertNotNull(updatedCaptain, "Captain should still exist");
                    AssertEqual(MissionStatusEnum.Failed, updatedMission!.Status, "Mission should be failed when recovery relaunch fails");
                    AssertContains("synthetic relaunch failure", updatedMission.FailureReason ?? String.Empty);
                    ArmadaEvent failed = (await testDb.Driver.Events.EnumerateByTypeAsync(MissionActivityEvents.Failed, 10).ConfigureAwait(false)).Single();
                    AssertEqual(mission.Id, failed.MissionId, "the event names the mission");
                    AssertContains("synthetic relaunch failure", failed.Message, "and says why");
                    AssertEqual(MissionFailureKindEnum.StallRecoveryExhausted, updatedMission.FailureKind, "failure kind is recorded where the failure happens");
                    AssertEqual(CaptainStateEnum.Idle, updatedCaptain!.State, "Captain should return to Idle after failed recovery");
                    AssertNull(updatedCaptain.ActiveMissionIds.SingleOrDefault(), "Captain current mission should be cleared");
                    AssertEqual(0, docks.ReclaimCalls, "Failed stall recovery must retain uncommitted work");
                    AssertEqual(dock.Id, updatedMission.DockId, "Mission keeps the recovery location");
                }
            }));

            cases.Add(CaseAsync("abandoned_recovery_of_a_finished_mission_is_recorded", "A recovery that is given up after its mission was cancelled leaves an event and does not claim the mission failed", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    StubGitService git = new StubGitService { IsRepositoryResult = true };
                    StubDockService docks = new StubDockService();
                    CaptainService captainService = new CaptainService(logging, testDb.Driver, settings, git, docks);
                    captainService.OnLaunchAgent = async (Captain captain, Mission mission, Dock dock) =>
                    {
                        Mission cancelled = (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                        cancelled.Status = MissionStatusEnum.Cancelled;
                        await testDb.Driver.Missions.UpdateAsync(cancelled).ConfigureAwait(false);
                        throw new InvalidOperationException("synthetic relaunch failure");
                    };

                    Vessel vessel = new Vessel("recover-vessel", "https://github.com/test/repo.git");
                    vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                    Captain captain = new Captain("recover-captain");
                    captain.State = CaptainStateEnum.Working;
                    captain.Assignment = new Mission { Id = "msn_recover_test" };
                    captain.Assignment ??= new Mission("fixture assignment"); captain.Assignment.DockId = "dck_recover_test";
                    captain.RecoveryAttempts = 0;
                    captain = await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);

                    Mission mission = new Mission("Recover Mission");
                    mission.Id = "msn_recover_test";
                    mission.VesselId = vessel.Id;
                    mission.CaptainId = captain.Id;
                    mission.DockId = "dck_recover_test";
                    mission.Status = MissionStatusEnum.InProgress;
                    mission.ProcessId = 4444;
                    mission = await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    Dock dock = new Dock(vessel.Id);
                    dock.Id = "dck_recover_test";
                    dock.CaptainId = captain.Id;
                    dock.WorktreePath = Path.Combine(Path.GetTempPath(), "armada_test_recover_" + Guid.NewGuid().ToString("N"));
                    dock.Active = true;
                    await testDb.Driver.Docks.CreateAsync(dock).ConfigureAwait(false);

                    await captainService.TryRecoverAsync(captain).ConfigureAwait(false);

                    AssertEqual(MissionStatusEnum.Cancelled, (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status, "the mission keeps the state it moved to");
                    AssertEqual(0, (await testDb.Driver.Events.EnumerateByTypeAsync(MissionActivityEvents.Failed, 10).ConfigureAwait(false)).Count, "nothing says the mission failed");
                    ArmadaEvent abandoned = (await testDb.Driver.Events.EnumerateByTypeAsync(MissionActivityEvents.RecoveryAbandoned, 10).ConfigureAwait(false)).Single();
                    AssertEqual(mission.Id, abandoned.MissionId, "the event names the mission");
                    AssertContains("synthetic relaunch failure", abandoned.Message, "and says why the recovery ended");
                }
            }));

            cases.Add(CaseAsync("missing_recovery_dock_marks_mission_failed", "Missing recovery dock marks mission failed instead of leaving it active", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    StubGitService git = new StubGitService();
                    StubDockService docks = new StubDockService();
                    CaptainService captainService = new CaptainService(logging, testDb.Driver, settings, git, docks);

                    Captain captain = new Captain("missing-dock-captain");
                    captain.State = CaptainStateEnum.Working;
                    captain.Assignment = new Mission { Id = "msn_missing_dock" };
                    captain.Assignment ??= new Mission("fixture assignment"); captain.Assignment.DockId = "dck_missing_dock";
                    captain = await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);

                    Mission mission = new Mission("Missing Dock Mission");
                    mission.Id = "msn_missing_dock";
                    mission.CaptainId = captain.Id;
                    mission.DockId = "dck_missing_dock";
                    mission.Status = MissionStatusEnum.InProgress;
                    mission.ProcessId = 9999;
                    mission = await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    await captainService.TryRecoverAsync(captain).ConfigureAwait(false);

                    Mission? updatedMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    Captain? updatedCaptain = await testDb.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false);

                    AssertNotNull(updatedMission, "Mission should still exist");
                    AssertNotNull(updatedCaptain, "Captain should still exist");
                    AssertEqual(MissionStatusEnum.Failed, updatedMission!.Status, "Mission should be failed when recovery prerequisites are missing");
                    AssertContains("mission or dock could not be reloaded", updatedMission.FailureReason ?? String.Empty);
                    AssertEqual(MissionFailureKindEnum.Infra, updatedMission.FailureKind, "failure kind is recorded where the failure happens");
                    AssertEqual(CaptainStateEnum.Idle, updatedCaptain!.State, "Captain should return to Idle when recovery prerequisites are missing");
                    AssertNull(updatedCaptain.ActiveMissionIds.SingleOrDefault(), "Captain current mission should be cleared");
                }
            }));

            cases.Add(CaseAsync("cancelled_voyage_does_not_auto_recover_mission", "Cancelled voyage does not auto-recover mission", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    StubGitService git = new StubGitService();
                    StubDockService docks = new StubDockService();
                    CaptainService captainService = new CaptainService(logging, testDb.Driver, settings, git, docks);

                    int launchAttempts = 0;
                    captainService.OnLaunchAgent = (Captain captain, Mission mission, Dock dock) =>
                    {
                        launchAttempts++;
                        return Task.FromResult(7777);
                    };

                    Vessel vessel = new Vessel("recover-cancelled-vessel", "https://github.com/test/repo.git");
                    vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                    Voyage voyage = new Voyage("recover-cancelled-voyage");
                    voyage.Status = VoyageStatusEnum.Cancelled;
                    voyage = await testDb.Driver.Voyages.CreateAsync(voyage).ConfigureAwait(false);

                    Captain captain = new Captain("recover-cancelled-captain");
                    captain.State = CaptainStateEnum.Working;
                    captain.Assignment = new Mission { Id = "msn_recover_cancelled" };
                    captain.Assignment ??= new Mission("fixture assignment"); captain.Assignment.DockId = "dck_recover_cancelled";
                    captain = await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);

                    Mission mission = new Mission("Cancelled Voyage Mission");
                    mission.Id = "msn_recover_cancelled";
                    mission.VesselId = vessel.Id;
                    mission.VoyageId = voyage.Id;
                    mission.CaptainId = captain.Id;
                    mission.DockId = "dck_recover_cancelled";
                    mission.Status = MissionStatusEnum.InProgress;
                    mission.ProcessId = 5555;
                    mission = await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    Dock dock = new Dock(vessel.Id);
                    dock.Id = "dck_recover_cancelled";
                    dock.CaptainId = captain.Id;
                    dock.WorktreePath = Path.Combine(Path.GetTempPath(), "armada_test_recover_cancelled_" + Guid.NewGuid().ToString("N"));
                    dock.Active = true;
                    await testDb.Driver.Docks.CreateAsync(dock).ConfigureAwait(false);

                    await captainService.TryRecoverAsync(captain).ConfigureAwait(false);

                    Mission? updatedMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    Captain? updatedCaptain = await testDb.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false);

                    AssertNotNull(updatedMission, "Mission should still exist");
                    AssertNotNull(updatedCaptain, "Captain should still exist");
                    AssertEqual(0, launchAttempts, "Cancelled-voyage mission should not be relaunched");
                    AssertEqual(MissionStatusEnum.Cancelled, updatedMission!.Status, "Mission should be cancelled when its voyage is cancelled");
                    AssertEqual(CaptainStateEnum.Idle, updatedCaptain!.State, "Captain should return to Idle when recovery is skipped");
                    AssertNull(updatedCaptain.ActiveMissionIds.SingleOrDefault(), "Captain current mission should be cleared");
                    AssertEqual(1, docks.ReclaimCalls, "Dock should be reclaimed when recovery is skipped");
                }
            }));

            cases.Add(CaseAsync("healthy_recovery_worktree_relaunch_skips_repair", "Healthy recovery worktree relaunch skips destructive repair", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule logging = CreateLogging();
                    ArmadaSettings settings = CreateSettings();
                    StubGitService git = new StubGitService { IsRepositoryResult = true };
                    StubDockService docks = new StubDockService();
                    CaptainService captainService = new CaptainService(logging, testDb.Driver, settings, git, docks);

                    captainService.OnLaunchAgent = (Captain captain, Mission mission, Dock dock) =>
                    {
                        return Task.FromResult(12345);
                    };

                    Vessel vessel = new Vessel("recover-healthy-vessel", "https://github.com/test/repo.git");
                    vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                    Captain captain = new Captain("recover-healthy-captain");
                    captain.State = CaptainStateEnum.Working;
                    captain.Assignment = new Mission { Id = "msn_recover_healthy" };
                    captain.Assignment ??= new Mission("fixture assignment"); captain.Assignment.DockId = "dck_recover_healthy";
                    captain = await CaptainAssignmentFixture.CreateAsync(testDb.Driver, captain).ConfigureAwait(false);

                    Mission mission = new Mission("Healthy Recovery Mission");
                    mission.Id = "msn_recover_healthy";
                    mission.VesselId = vessel.Id;
                    mission.CaptainId = captain.Id;
                    mission.DockId = "dck_recover_healthy";
                    mission.Status = MissionStatusEnum.InProgress;
                    mission.ProcessId = 2222;
                    mission = await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                    Dock dock = new Dock(vessel.Id);
                    dock.Id = "dck_recover_healthy";
                    dock.CaptainId = captain.Id;
                    dock.WorktreePath = Path.Combine(Path.GetTempPath(), "armada_test_recover_healthy_" + Guid.NewGuid().ToString("N"));
                    dock.Active = true;
                    await testDb.Driver.Docks.CreateAsync(dock).ConfigureAwait(false);

                    await captainService.TryRecoverAsync(captain).ConfigureAwait(false);

                    Mission? updatedMission = await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    Captain? updatedCaptain = await testDb.Driver.Captains.ReadAsync(captain.Id).ConfigureAwait(false);

                    AssertNotNull(updatedMission, "Mission should still exist");
                    AssertNotNull(updatedCaptain, "Captain should still exist");
                    AssertEqual(MissionStatusEnum.InProgress, updatedMission!.Status, "Mission should remain in progress after successful recovery");
                    AssertEqual(12345, updatedMission.ProcessId, "Mission should capture the relaunched process id");
                    AssertEqual(CaptainStateEnum.Working, updatedCaptain!.State, "Captain should remain working after successful recovery");
                    AssertNull(updatedCaptain.ProcessId, "mission process is not stored on the captain");
                    AssertEqual(12345, updatedMission.ProcessId, "Mission owns the relaunched process");
                    AssertEqual(1, git.IsRepositoryCalls, "Recovery should check whether the dock worktree is usable");
                    AssertEqual(0, git.RepairWorktreeCalls, "Recovery should not destructively repair a healthy worktree");
                    ArmadaEvent again = (await testDb.Driver.Events.EnumerateByTypeAsync(MissionActivityEvents.RecoveryAttempted, 10).ConfigureAwait(false)).Single();
                    AssertEqual(mission.Id, again.MissionId, "the recovery attempt names the mission");
                    AssertEqual(captain.Id, again.CaptainId, "and the captain");
                    AssertContains("Recovery attempt 1 of ", again.Message, "and which attempt it was");
                }
            }));

            cases.Add(CaseAsync("operator_stop_preserves_uncommitted_work_before_reclaim", "An operator stop commits and pushes uncommitted dock work as WIP before reclaiming the dock", TestTags.Positive, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Test.Shared.Infrastructure.StubGitService git = new Test.Shared.Infrastructure.StubGitService();
                git.WorkingTreeStatusResult = new GitWorkingTreeStatus { ModifiedCount = 2 };
                git.HeadCommitResult = "feedface0001";
                StubDockService docks = new StubDockService();
                int commitsAtReclaim = -1;
                docks.OnReclaim = () => commitsAtReclaim = git.CommitAllCalls.Count;
                string worktree = Path.Combine(Path.GetTempPath(), "armada_test_wip_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(worktree);
                try
                {
                    CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), git, docks);
                    StopFixture fixture = await CreateStopFixtureAsync(db, worktree, "Worker").ConfigureAwait(false);

                    await service.RecallAsync(fixture.Captain.Id, null, new OperatorStopContext(OperatorStopContext.SourceRestStopCaptain, "usr_wip")).ConfigureAwait(false);

                    Mission stopped = (await db.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Cancelled, stopped.Status);
                    AssertEqual(MissionFailureKindEnum.OperatorAction, stopped.FailureKind);
                    AssertEqual(1, git.CommitAllCalls.Count, "the dirty worktree is committed");
                    AssertEqual(worktree, git.CommitAllCalls[0]);
                    AssertEqual(1, git.PushCalls.Count, "the WIP commit is pushed");
                    AssertEqual(1, commitsAtReclaim, "the commit happens before the dock is reclaimed");
                    AssertEqual(1, docks.ReclaimCalls);
                    AssertContains("Stopped by operator (usr_wip) via stop_captain (REST)", stopped.FailureReason ?? "");
                    AssertContains("WIP commit feedface0001 on branch armada/stop/wip (pushed).", stopped.FailureReason ?? "");

                    List<ArmadaEvent> events = await db.Driver.Events.EnumerateByMissionAsync(fixture.Mission.Id).ConfigureAwait(false);
                    ArmadaEvent? evt = events.Find(e => e.EventType == "mission.stopped_by_operator");
                    AssertNotNull(evt, "event emitted");
                    OperatorStopEventPayload payload = System.Text.Json.JsonSerializer.Deserialize<OperatorStopEventPayload>(evt!.Payload!)!;
                    AssertEqual("feedface0001", payload.WipCommitHash);
                    AssertTrue(payload.WipPushed, "payload records the push");
                    AssertEqual(fixture.Dock.Id, payload.DockId);
                }
                finally
                {
                    try { Directory.Delete(worktree, true); } catch { }
                }
            }));

            cases.Add(CaseAsync("operator_stop_clean_worktree_makes_no_commit", "An operator stop with a clean worktree makes no WIP commit", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Test.Shared.Infrastructure.StubGitService git = new Test.Shared.Infrastructure.StubGitService();
                StubDockService docks = new StubDockService();
                string worktree = Path.Combine(Path.GetTempPath(), "armada_test_wip_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(worktree);
                try
                {
                    CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), git, docks);
                    StopFixture fixture = await CreateStopFixtureAsync(db, worktree, "Worker").ConfigureAwait(false);

                    await service.RecallAsync(fixture.Captain.Id).ConfigureAwait(false);

                    Mission stopped = (await db.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Cancelled, stopped.Status);
                    AssertEqual(0, git.CommitAllCalls.Count, "nothing to preserve");
                    AssertEqual(0, git.PushCalls.Count, "nothing to push");
                    AssertFalse((stopped.FailureReason ?? "").Contains("WIP", StringComparison.Ordinal), "no WIP note: " + stopped.FailureReason);
                    AssertEqual(1, docks.ReclaimCalls);
                }
                finally
                {
                    try { Directory.Delete(worktree, true); } catch { }
                }
            }));

            cases.Add(CaseAsync("operator_stop_push_failure_still_stops", "A WIP push failure is recorded and never blocks the stop", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Test.Shared.Infrastructure.StubGitService git = new Test.Shared.Infrastructure.StubGitService();
                git.WorkingTreeStatusResult = new GitWorkingTreeStatus { UntrackedCount = 1 };
                git.ShouldThrowOnPush = true;
                StubDockService docks = new StubDockService();
                string worktree = Path.Combine(Path.GetTempPath(), "armada_test_wip_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(worktree);
                try
                {
                    CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), git, docks);
                    StopFixture fixture = await CreateStopFixtureAsync(db, worktree, "Worker").ConfigureAwait(false);

                    await service.RecallAsync(fixture.Captain.Id).ConfigureAwait(false);

                    Mission stopped = (await db.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    Captain captain = (await db.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Cancelled, stopped.Status);
                    AssertEqual(1, git.CommitAllCalls.Count);
                    AssertContains("(not pushed).", stopped.FailureReason ?? "");
                    AssertEqual(CaptainStateEnum.Idle, captain.State, "the captain is still released");
                    AssertEqual(1, docks.ReclaimCalls);
                }
                finally
                {
                    try { Directory.Delete(worktree, true); } catch { }
                }
            }));

            cases.Add(CaseAsync("operator_stop_judge_makes_no_wip_commit", "A Judge's dock is not committed on stop", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Test.Shared.Infrastructure.StubGitService git = new Test.Shared.Infrastructure.StubGitService();
                git.WorkingTreeStatusResult = new GitWorkingTreeStatus { ModifiedCount = 1 };
                StubDockService docks = new StubDockService();
                string worktree = Path.Combine(Path.GetTempPath(), "armada_test_wip_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(worktree);
                try
                {
                    CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), git, docks);
                    StopFixture fixture = await CreateStopFixtureAsync(db, worktree, "Judge").ConfigureAwait(false);

                    await service.RecallAsync(fixture.Captain.Id).ConfigureAwait(false);

                    AssertEqual(0, git.CommitAllCalls.Count, "a Judge never changes the branch");
                    AssertEqual(MissionStatusEnum.Cancelled, (await db.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.Status);
                }
                finally
                {
                    try { Directory.Delete(worktree, true); } catch { }
                }
            }));

            cases.Add(CaseAsync("recall_leaves_already_cancelled_mission_alone", "Recalling the captain of an already cancelled mission keeps its status and reason", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Test.Shared.Infrastructure.StubGitService git = new Test.Shared.Infrastructure.StubGitService();
                StubDockService docks = new StubDockService();
                CaptainService service = new CaptainService(CreateLogging(), db.Driver, CreateSettings(), git, docks);
                Mission mission = await db.Driver.Missions.CreateAsync(new Mission("halted") { Status = MissionStatusEnum.Cancelled, FailureReason = "Voyage halted", FailureKind = MissionFailureKindEnum.DependencyFailed }).ConfigureAwait(false);
                Captain captain = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("halted") { State = CaptainStateEnum.Working, Assignment = new Mission { Id = mission.Id }}).ConfigureAwait(false);

                await service.RecallAsync(captain.Id).ConfigureAwait(false);

                Mission after = (await db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertEqual("Voyage halted", after.FailureReason);
                AssertEqual(MissionFailureKindEnum.DependencyFailed, after.FailureKind);
                List<ArmadaEvent> events = await db.Driver.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false);
                AssertFalse(events.Exists(e => e.EventType == "mission.stopped_by_operator"), "no operator-stop event for a mission that was not running");
            }));

            cases.Add(CaseAsync("failed_recovery_cleanup_is_logged", "When failing the mission after a broken recovery fails too, a warning names the captain, the mission and the error", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                StubGitService git = new StubGitService { IsRepositoryResult = true };
                CaptainService service = new CaptainService(logging, db.Driver, CreateSettings(), git, new StubDockService());
                StopFixture fixture = await CreateStopFixtureAsync(db, Path.Combine(Path.GetTempPath(), "armada_test_recover_" + Guid.NewGuid().ToString("N")), "Software Engineer").ConfigureAwait(false);
                using CancellationTokenSource stopping = new CancellationTokenSource();
                int launches = 0;
                service.OnLaunchAgent = (_, _, _) =>
                {
                    // Every write after this one is refused, so neither attempt to fail the mission can succeed.
                    launches++;
                    stopping.Cancel();
                    throw new InvalidOperationException("synthetic relaunch failure");
                };

                await service.TryRecoverAsync(fixture.Captain, token: stopping.Token).ConfigureAwait(false);

                AssertEqual(1, launches, "the recovery reached the relaunch");
                string text = await File.ReadAllTextAsync(log).ConfigureAwait(false);
                AssertContains("recovery launch failed for captain " + fixture.Captain.Id, text, "the log file records warnings");
                string warning = text.Substring(Math.Max(0, text.IndexOf("could not finish the failed recovery", StringComparison.Ordinal)));
                AssertContains("could not finish the failed recovery of captain " + fixture.Captain.Id + " and mission " + fixture.Mission.Id + ": ", warning);
                AssertContains("CanceledException", warning, "the warning carries the error");
                AssertEqual(MissionStatusEnum.InProgress, (await db.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.Status, "the mission is left as it was");
            }));

            cases.Add(CaseAsync("failed_last_captain_update_names_the_mission", "When the cleanup of a broken recovery released the assignment before its last captain update failed, the warning still names the mission", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                StubGitService git = new StubGitService { IsRepositoryResult = true };
                CaptainService service = new CaptainService(logging, db.Driver, CreateSettings(), git, new StubDockService());
                StopFixture fixture = await CreateStopFixtureAsync(db, Path.Combine(Path.GetTempPath(), "armada_test_recover_" + Guid.NewGuid().ToString("N")), "Software Engineer").ConfigureAwait(false);
                bool refusing = false;
                service.OnLaunchAgent = async (_, _, _) =>
                {
                    await RefuseCaptainUpdatesAsync(db).ConfigureAwait(false);
                    refusing = true;
                    throw new InvalidOperationException("synthetic relaunch failure");
                };

                try
                {
                    await service.TryRecoverAsync(fixture.Captain).ConfigureAwait(false);
                }
                finally
                {
                    if (refusing) await AllowCaptainUpdatesAsync(db).ConfigureAwait(false);
                }

                AssertTrue(refusing, "the recovery reached the relaunch");
                AssertNull(fixture.Captain.Assignment, "the cleanup cleared the assignment");
                string text = await File.ReadAllTextAsync(log).ConfigureAwait(false);
                string warning = text.Substring(Math.Max(0, text.IndexOf("could not finish the failed recovery", StringComparison.Ordinal)));
                AssertContains("could not finish the failed recovery of captain " + fixture.Captain.Id + " and mission " + fixture.Mission.Id + ": ", warning);
                AssertContains("captain update refused", warning, "the warning carries the error");
                AssertEqual(MissionStatusEnum.Failed, (await db.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.Status, "the first cleanup failed the mission");
            }));

            cases.Add(CaseAsync("failed_context_dock_removal_is_logged", "When the broken dock of a Model Context build cannot be removed, a warning names the dock, the vessel and the error, and the build still reports the missing worktree", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                logging.Warn("capture probe");
                Vessel vessel = await db.Driver.Vessels.CreateAsync(new Vessel("context-vessel", "https://github.com/test/repo.git")).ConfigureAwait(false);
                Captain captain = await db.Driver.Captains.CreateAsync(new Captain("context-captain")).ConfigureAwait(false);
                Dock dock = new Dock(vessel.Id) { WorktreePath = Path.Combine(Path.GetTempPath(), "armada_test_missing_" + Guid.NewGuid().ToString("N")) };
                StubDockService docks = new StubDockService { ProvisionResult = dock, OnReclaim = () => throw new InvalidOperationException("synthetic reclaim failure") };
                VesselContextService service = new VesselContextService(db.Driver, new AgentRuntimeFactory(logging), docks, new PromptTemplateService(db.Driver, logging), logging);

                string? failure = null;
                try { await service.BuildAsync(vessel.Id, captain.Id, null).ConfigureAwait(false); }
                catch (InvalidOperationException ex) { failure = ex.Message; }

                AssertEqual("The provisioned worktree is missing on disk.", failure, "the caller hears the same error as before");
                string text = await File.ReadAllTextAsync(log).ConfigureAwait(false);
                AssertContains("capture probe", text, "the log file records warnings");
                AssertContains("failed to reclaim broken context dock " + dock.Id + " of vessel " + vessel.Id + ": ", text);
                AssertContains("synthetic reclaim failure", text, "the warning carries the error");
            }));

            cases.Add(CaseAsync("finished_recovery_cleanup_logs_no_failure", "When a broken relaunch is cleaned up, the mission fails, the captain is released and no warning claims that the cleanup failed", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                StubGitService git = new StubGitService { IsRepositoryResult = true };
                CaptainService service = new CaptainService(logging, db.Driver, CreateSettings(), git, new StubDockService());
                StopFixture fixture = await CreateStopFixtureAsync(db, Path.Combine(Path.GetTempPath(), "armada_test_recover_" + Guid.NewGuid().ToString("N")), "Software Engineer").ConfigureAwait(false);
                service.OnLaunchAgent = (_, _, _) => throw new InvalidOperationException("synthetic relaunch failure");

                await service.TryRecoverAsync(fixture.Captain).ConfigureAwait(false);

                string text = await File.ReadAllTextAsync(log).ConfigureAwait(false);
                AssertContains("recovery launch failed for captain " + fixture.Captain.Id, text, "the log file records warnings");
                AssertFalse(text.Contains("could not finish the failed recovery", StringComparison.Ordinal), "no warning about a cleanup that worked");
                AssertEqual(MissionStatusEnum.Failed, (await db.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.Status, "the mission failed");
                AssertEqual(CaptainStateEnum.Idle, (await db.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!.State, "the captain is released");
            }));

            cases.Add(CaseAsync("removed_context_dock_logs_no_failure", "When the broken dock of a Model Context build is removed, no warning claims that the removal failed", TestTags.Negative, async () =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = VaultFixtures.Logging(out string log);
                logging.Warn("capture probe");
                Vessel vessel = await db.Driver.Vessels.CreateAsync(new Vessel("context-vessel", "https://github.com/test/repo.git")).ConfigureAwait(false);
                Captain captain = await db.Driver.Captains.CreateAsync(new Captain("context-captain")).ConfigureAwait(false);
                StubDockService docks = new StubDockService { ProvisionResult = new Dock(vessel.Id) { WorktreePath = Path.Combine(Path.GetTempPath(), "armada_test_missing_" + Guid.NewGuid().ToString("N")) } };
                VesselContextService service = new VesselContextService(db.Driver, new AgentRuntimeFactory(logging), docks, new PromptTemplateService(db.Driver, logging), logging);

                string? failure = null;
                try { await service.BuildAsync(vessel.Id, captain.Id, null).ConfigureAwait(false); }
                catch (InvalidOperationException ex) { failure = ex.Message; }

                AssertEqual("The provisioned worktree is missing on disk.", failure, "the caller hears of the missing worktree");
                AssertEqual(1, docks.ReclaimCalls, "the dock was removed once");
                string text = await File.ReadAllTextAsync(log).ConfigureAwait(false);
                AssertContains("capture probe", text, "the log file records warnings");
                AssertFalse(text.Contains("failed to reclaim", StringComparison.Ordinal), "no warning about a removal that worked");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Captain Service",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static ArmadaSettings CreateSettings()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_test_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_test_repos_" + Guid.NewGuid().ToString("N"));
            settings.LogDirectory = Path.Combine(Path.GetTempPath(), "armada_test_logs_" + Guid.NewGuid().ToString("N"));
            return settings;
        }

        // Refuses the full captain update, which writes the name; releasing an assignment does not write it.
        private static Task RefuseCaptainUpdatesAsync(TestDatabase db)
        {
            return ExecuteAsync(db, TestDatabaseConfig.IsSqlite
                ? "CREATE TRIGGER armada_test_refuse_captain BEFORE UPDATE OF name ON captains BEGIN SELECT RAISE(ABORT, 'captain update refused'); END;"
                : "CREATE OR REPLACE FUNCTION armada_test_refuse_captain_fn() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'captain update refused'; END $$; "
                    + "CREATE TRIGGER armada_test_refuse_captain BEFORE UPDATE OF name ON captains FOR EACH ROW EXECUTE FUNCTION armada_test_refuse_captain_fn();");
        }

        private static Task AllowCaptainUpdatesAsync(TestDatabase db)
        {
            return ExecuteAsync(db, TestDatabaseConfig.IsSqlite
                ? "DROP TRIGGER armada_test_refuse_captain;"
                : "DROP TRIGGER armada_test_refuse_captain ON captains; DROP FUNCTION armada_test_refuse_captain_fn();");
        }

        private static async Task ExecuteAsync(TestDatabase db, string sql)
        {
            using DbConnection connection = TestDatabaseConfig.IsSqlite ? new SqliteConnection(db.ConnectionString) : new NpgsqlConnection(db.ConnectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        private static async Task<StopFixture> CreateStopFixtureAsync(TestDatabase db, string worktree, string employee)
        {
            Vessel vessel = await db.Driver.Vessels.CreateAsync(new Vessel("stop-vessel", "https://github.com/test/repo.git")).ConfigureAwait(false);
            Mission mission = await db.Driver.Missions.CreateAsync(new Mission("stop with work") { Status = MissionStatusEnum.InProgress, VesselId = vessel.Id, EmployeeName = employee }).ConfigureAwait(false);
            Dock dock = new Dock(vessel.Id);
            dock.WorktreePath = worktree;
            dock.BranchName = "armada/stop/wip";
            dock.Active = true;
            dock = await db.Driver.Docks.CreateAsync(dock).ConfigureAwait(false);
            Captain captain = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("stopper")
            {
                State = CaptainStateEnum.Working, Assignment = new Mission { Id = mission.Id, DockId = dock.Id }}).ConfigureAwait(false);
            mission.DockId = dock.Id;
            mission.CaptainId = captain.Id;
            await db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
            return new StopFixture(captain, mission, dock);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion

        #region Private-Types

        /// <summary>
        /// Dock service stub that records reclaim calls and throws for unused operations.
        /// </summary>
        private sealed class StopFixture
        {
            public Captain Captain { get; }
            public Mission Mission { get; }
            public Dock Dock { get; }

            public StopFixture(Captain captain, Mission mission, Dock dock)
            {
                Captain = captain;
                Mission = mission;
                Dock = dock;
            }
        }

        private sealed class StubDockService : IDockService
        {
            public int ReclaimCalls { get; private set; } = 0;

            public Action? OnReclaim { get; set; } = null;

            public Dock? ProvisionResult { get; set; } = null;

            public Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId = null, CancellationToken token = default)
            {
                if (ProvisionResult != null) return Task.FromResult<Dock?>(ProvisionResult);
                throw new NotImplementedException();
            }

            public Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task<bool> ReclaimAsync(string dockId, string? tenantId = null, CancellationToken token = default, string? forceReason = null, string caller = "")
            {
                OnReclaim?.Invoke();
                ReclaimCalls++;
                return Task.FromResult(true);
            }

            public Task RepairAsync(string dockId, string? tenantId = null, CancellationToken token = default)
            {
                return Task.CompletedTask;
            }

            public Task<DockRemovalResult> UnstickAsync(string dockId, string? tenantId = null, CancellationToken token = default)
            {
                ReclaimCalls++;
                return Task.FromResult(new DockRemovalResult(DockRemovalOutcomeEnum.Removed));
            }

            public Task<bool> DeleteAsync(string dockId, string? tenantId = null, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }

            public Task PurgeAsync(string dockId, string? tenantId = null, CancellationToken token = default)
            {
                throw new NotImplementedException();
            }
        }

        /// <summary>
        /// Git service stub that records repository and repair probe counts and throws for
        /// unused operations. Verifies recovery does not destructively repair a healthy worktree.
        /// </summary>
        private sealed class StubGitService : IGitService
        {
            // R17-3.3: no longer default interface methods; the behavior a double without its own answer had.
            public Task<bool> CommitAllAsync(string worktreePath, string message, CancellationToken token = default) => Task.FromResult(false);
            public Task<Armada.Core.Models.GitWorkingTreeStatus?> SetAsideChangesAsync(string worktreePath, string refName, string message, CancellationToken token = default) => Task.FromResult<Armada.Core.Models.GitWorkingTreeStatus?>(null);
            public Task CreateWorktreeFromFetchedRefsAsync(string repoPath, string worktreePath, string branchName, string baseBranch, CancellationToken token = default) => CreateWorktreeAsync(repoPath, worktreePath, branchName, baseBranch, token);
            public Task FastForwardVerifiedCommitAsync(string targetWorkDir, string sourceRepoPath, string commitHash, string targetBranch, CancellationToken token = default) => throw new NotSupportedException("This git service cannot fast-forward a verified commit.");
            public Task FetchBranchAsync(string repoPath, string branch, CancellationToken token = default) => FetchRemotesAsync(repoPath, token);
            public Task<IReadOnlyList<string>> FindCommitsByTrailerAsync(string repoPath, string revision, string trailerKey, string trailerValue, DateTime? sinceUtc, int maxCount, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
            public Task<GitCommitRange?> GetCommitRangeAsync(string repoPath, string fromRef, string toRef, int limit, CancellationToken token = default) => Task.FromResult<GitCommitRange?>(null);
            public Task<string?> GetMergeBaseAsync(string repoPath, string a, string b, CancellationToken token = default) => Task.FromResult<string?>(null);
            public Task<IReadOnlyList<GitWorktreeEntry>?> ListWorktreeEntriesAsync(string repoPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<GitWorktreeEntry>?>(null);
            public Task<GitCommitMergeResult> MergeCommitAsync(string worktreePath, string commitHash, string? fetchBranch, string message, CancellationToken token = default) => Task.FromResult(new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Failed, "This git service cannot merge commits."));
            public Task PushVerifiedCommitAsync(string worktreePath, string commitHash, string targetBranch, CancellationToken token = default) => throw new NotSupportedException("This git service cannot publish a verified commit.");
            public Task<List<string>> RemoveUntrackedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult(new List<string>());
            public Task ValidatePublishedAncestryAsync(string worktreePath, string checkoutPath, string targetBranch, string commitHash, CancellationToken token = default) => Task.CompletedTask;

            public bool IsRepositoryResult { get; set; }
            public int IsRepositoryCalls { get; private set; }
            public int RepairWorktreeCalls { get; private set; }

            public Task CloneBareAsync(string repoUrl, string localPath, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task CreateWorktreeAsync(string repoPath, string worktreePath, string branchName, string baseBranch = "main", CancellationToken token = default) { throw new NotImplementedException(); }
            public Task RemoveWorktreeAsync(string worktreePath, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task FetchAsync(string repoPath, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task PushBranchAsync(string worktreePath, string remoteName = "origin", CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<string> CreatePullRequestAsync(string worktreePath, string title, string body, string? baseBranch = null, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task RepairWorktreeAsync(string worktreePath, CancellationToken token = default)
            {
                RepairWorktreeCalls++;
                return Task.CompletedTask;
            }
            public Task<bool> IsRepositoryAsync(string path, CancellationToken token = default)
            {
                IsRepositoryCalls++;
                return Task.FromResult(IsRepositoryResult);
            }
            public Task DeleteLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task DeleteRemoteBranchAsync(string repoPath, string branchName, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task PruneWorktreesAsync(string repoPath, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task EnableAutoMergeAsync(string worktreePath, string prUrl, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task MergeBranchLocalAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch = null, string? commitMessage = null, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task PullAsync(string workingDirectory, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<string> DiffAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<Armada.Core.Models.GitChangedFile>> GetBranchChangesAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<string?> GetHeadCommitHashAsync(string worktreePath, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<string>> GetChangedFilesSinceAsync(string worktreePath, string startCommit, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<string>> GetConflictedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            public Task<IReadOnlyList<string>> ListConflictedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
            public Task<PullRequestStateEnum> ReadPullRequestStateAsync(string workingDirectory, string prUrl, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<bool> BranchExistsAsync(string repoPath, string branchName, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<bool> EnsureLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<bool> ForceAdvanceBranchAsync(string worktreePath, string branchName, string commitHash, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<string>> GetRecentCommitsForPathsAsync(string worktreePath, IReadOnlyList<string> paths, int maxPerPath, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<string>> FindExistingSubjectTermsAsync(string worktreePath, IReadOnlyList<string> terms, CancellationToken token = default) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<Armada.Core.Models.BranchInfo>> ListBranchesAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default) => Task.FromResult<IReadOnlyList<Armada.Core.Models.BranchInfo>>(new List<Armada.Core.Models.BranchInfo>());
            public Task<IReadOnlyList<Armada.Core.Models.BranchInfo>> ListBranchTipsAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default) => Task.FromResult<IReadOnlyList<Armada.Core.Models.BranchInfo>>(new List<Armada.Core.Models.BranchInfo>());
            public Task MeasureBranchDivergenceAsync(string repoPath, string defaultBranch, IReadOnlyList<Armada.Core.Models.BranchInfo> branches, CancellationToken token = default) => Task.CompletedTask;
            public Task FetchRemotesAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;
            public Task<Armada.Core.Models.GitDivergenceCounts?> GetDivergenceAsync(string repoPath, string baseRef, string headRef, CancellationToken token = default) => Task.FromResult<Armada.Core.Models.GitDivergenceCounts?>(null);
            public Task<bool?> IsAncestorAsync(string repoPath, string ancestorRef, string descendantRef, CancellationToken token = default) => Task.FromResult<bool?>(null);
            public Task<Armada.Core.Models.GitWorkingTreeStatus> GetWorkingTreeStatusAsync(string repoPath, CancellationToken token = default) => Task.FromResult(new Armada.Core.Models.GitWorkingTreeStatus());
            public Task<string?> GetCurrentBranchAsync(string repoPath, CancellationToken token = default) => Task.FromResult<string?>(null);
            public Task<DateTime?> GetLastCommitUtcAsync(string repoPath, CancellationToken token = default) => Task.FromResult<DateTime?>(null);
            public Task<IReadOnlyList<string>> ListTrackedFilesAsync(string repoPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
            public Task<bool> IsBareRepositoryAsync(string path, CancellationToken token = default) => Task.FromResult(false);
            public Task<string?> ResolveBranchTipAsync(string repoPath, string branch, CancellationToken token = default) => Task.FromResult<string?>(null);
            public Task<VesselCommitActivity> GetCommitActivityAsync(string repoPath, string branch, DateTime fromDate, DateTime toDate, int utcOffsetMinutes, CancellationToken token = default) => Task.FromResult(new VesselCommitActivity { Branch = branch });
            public Task<GitCommitLogPage> GetCommitLogAsync(string repoPath, string tipSha, long? untilUnixSeconds, int skip, int limit, CancellationToken token = default) => Task.FromResult(new GitCommitLogPage());
            public Task PushLocalBranchAsync(string repoPath, string branchName, string remoteName = "origin", CancellationToken token = default) => Task.CompletedTask;
            public Task MergeBranchesAsync(string repoPath, string sourceBranch, string targetBranch, bool push, CancellationToken token = default) => Task.CompletedTask;
        }

        #endregion
    }
}
