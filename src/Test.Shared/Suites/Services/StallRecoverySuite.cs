namespace Test.Shared.Suites.Services
{
    using System.Linq;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The heartbeat watchdog's stall branch in <see cref="AdmiralService.HealthCheckAsync"/>: a captain whose process
    /// is alive but has produced no output for longer than <see cref="ArmadaSettings.StallThresholdMinutes"/>. The
    /// test process itself stands in for the "alive" agent process, and OnStopAgent is a recorder, so nothing is killed.
    /// </summary>
    public sealed class StallRecoverySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.StallRecovery";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("stall_under_limit_stops_and_relaunches", "Stalled captain under the recovery limit is stopped and relaunched", TestTags.Reliability, async () =>
            {
                using MeasurementLog measured = new MeasurementLog("armada.captains.");
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    settings.MaxRecoveryAttempts = 2;
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-(settings.StallThresholdMinutes + 5))).ConfigureAwait(false);

                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                    Captain? captain = await testDb.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false);
                    Mission? mission = await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false);
                    AssertEqual(1, fixture.Stopped.Count, "stalled process is stopped before recovery");
                    AssertEqual(1, fixture.Launched.Count, "agent is relaunched in the same dock");
                    AssertEqual(1, captain!.RecoveryAttempts, "recovery attempt counted");
                    AssertEqual(CaptainStateEnum.Working, captain.State);
                    AssertEqual(MissionStatusEnum.InProgress, mission!.Status, "mission keeps running after recovery");
                    AssertEqual(4242, mission.ProcessId, "mission records the relaunched process");
                }
                AssertTrue(measured.Sum("armada.captains.stalls") >= 1 && measured.Sum("armada.captains.recoveries") >= 1, "the stall and the recovery are counted");
            }));

            cases.Add(CaseAsync("stall_recovery_exhausted_fails_mission_and_releases", "Stalled captain with recovery exhausted fails the mission and is released", TestTags.Reliability, async () =>
            {
                using MeasurementLog measured = new MeasurementLog("armada.missions.failed");
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    settings.MaxRecoveryAttempts = 1;
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-(settings.StallThresholdMinutes + 5))).ConfigureAwait(false);
                    fixture.Captain.RecoveryAttempts = 1;
                    await CaptainAssignmentFixture.UpdateAsync(testDb.Driver, fixture.Captain).ConfigureAwait(false);

                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                    Captain? captain = await testDb.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false);
                    Mission? mission = await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Failed, mission!.Status);
                    AssertStartsWith("Captain stalled, recovery exhausted.", mission.FailureReason!);
                    AssertContains("configured stall threshold: 10 min", mission.FailureReason!);
                    AssertContains("Remediation:", mission.FailureReason!);
                    AssertEqual(MissionFailureKindEnum.StallRecoveryExhausted, mission.FailureKind, "failure kind is recorded where the failure happens");
                    AssertNull(mission.ProcessId, "process id cleared");
                    AssertNotNull(mission.CompletedUtc, "completion time recorded");
                    AssertEqual(1, fixture.Stopped.Count, "stalled process is stopped");
                    AssertEqual(0, fixture.Launched.Count, "no relaunch after exhaustion");
                    AssertEqual(CaptainStateEnum.Idle, captain!.State, "captain released for new work");
                    AssertNull(captain.ActiveMissionIds.SingleOrDefault());

                    List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateByMissionAsync(fixture.Mission.Id).ConfigureAwait(false);
                    AssertTrue(events.Exists(e => e.EventType == "mission.failed"), "mission.failed event emitted");
                }
                AssertTrue(measured.Sum("armada.missions.failed") >= 1, "the failure is counted");
            }));

            cases.Add(CaseAsync("stalled_operate_stage_is_not_relaunched", "A stalled Operate stage is stopped and fails with recoveries left, and a relaunch asked for directly starts nothing either", TestTags.Negative, async () =>
            {
                foreach (bool direct in new[] { false, true })
                {
                    using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                    {
                        ArmadaSettings settings = CreateSettings();
                        settings.MaxRecoveryAttempts = 2;
                        StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-(settings.StallThresholdMinutes + 5))).ConfigureAwait(false);
                        fixture.Mission.Duty = DutyEnum.Operate;
                        await testDb.Driver.Missions.UpdateAsync(fixture.Mission).ConfigureAwait(false);

                        if (direct) await fixture.Captains.TryRecoverAsync(fixture.Captain, RecoveryCauseEnum.HostLost).ConfigureAwait(false);
                        else await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                        Mission? mission = await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false);
                        AssertEqual(MissionStatusEnum.Failed, mission!.Status, "direct " + direct);
                        AssertEqual(0, fixture.Launched.Count, "its commands are not run a second time");
                        if (direct) AssertContains("never started again on its own", mission.FailureReason ?? "");
                        else AssertEqual(1, fixture.Stopped.Count, "the stalled process is stopped");
                    }
                }
            }));

            cases.Add(CaseAsync("stall_is_judged_from_the_heartbeat_not_last_update", "R17-1.7: a mission whose record was just updated but whose output heartbeat is old is still stalled", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    settings.MaxRecoveryAttempts = 2;
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-(settings.StallThresholdMinutes + 5))).ConfigureAwait(false);
                    Mission touched = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    touched.Title = touched.Title + " (edited)";
                    await testDb.Driver.Missions.UpdateAsync(touched).ConfigureAwait(false);
                    AssertTrue(DateTime.UtcNow - (await testDb.Driver.Missions.ReadAsync(touched.Id).ConfigureAwait(false))!.LastUpdateUtc < TimeSpan.FromMinutes(1), "the record is fresh");

                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                    AssertEqual(1, fixture.Stopped.Count, "a fresh LastUpdateUtc does not hide a stale heartbeat");
                    AssertEqual(1, fixture.Launched.Count, "the stalled agent is relaunched");
                }
            }));

            cases.Add(CaseAsync("fresh_heartbeat_is_left_alone", "Captain with a recent heartbeat is not treated as stalled", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddSeconds(-30)).ConfigureAwait(false);

                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                    Captain? captain = await testDb.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false);
                    AssertEqual(0, fixture.Stopped.Count);
                    AssertEqual(0, fixture.Launched.Count);
                    AssertEqual(0, captain!.RecoveryAttempts);
                    AssertEqual(CaptainStateEnum.Working, captain.State);
                }
            }));

            cases.Add(CaseAsync("mission_being_launched_is_not_stalled", "A mission given out again with an old heartbeat is not judged stalled while or after its agent starts; a real stall is then found once", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                ArmadaSettings settings = CreateSettings();
                StallTestFixture fixture = await StallTestFixture.CreateAsync(db, settings, DateTime.UtcNow.AddMinutes(-139)).ConfigureAwait(false);
                await RequeueAsync(db, fixture).ConfigureAwait(false);
                fixture.Processes.Tracked = _ => true;
                int checksDuringLaunch = 0;
                fixture.Captains.OnLaunchAgent = async (Captain c, Mission m, Dock d) =>
                {
                    fixture.Launched.Add(c.Id);
                    // The health check runs after the agent has started and before its process id is stored.
                    if (Interlocked.Increment(ref checksDuringLaunch) == 1)
                    {
                        await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                        // The same while the dock is prepared, before the intent to launch is stored, however long that takes.
                        Mission preparing = (await db.Missions.ReadAsync(m.Id).ConfigureAwait(false))!;
                        AssertNotNull(preparing.LaunchIntentUtc, "the launch is announced before the agent starts");
                        preparing.LaunchIntentUtc = null;
                        await db.Missions.UpdateAsync(preparing).ConfigureAwait(false);
                        fixture.Admiral.Time = ClockAt(DateTime.UtcNow.AddMinutes(settings.StallThresholdMinutes * 3));
                        await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                        fixture.Admiral.Time = ClockAt(DateTime.UtcNow);
                    }
                    return 4242 + fixture.Launched.Count;
                };

                Mission pending = (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertTrue(pending.LastHeartbeatUtc < DateTime.UtcNow.AddMinutes(-130), "the old heartbeat is still stored");
                Vessel vessel = (await db.Vessels.ReadAsync(pending.VesselId!).ConfigureAwait(false))!;
                AssertTrue(await fixture.Admiral.Missions.TryAssignAsync(pending, vessel).ConfigureAwait(false), "the mission is launched");
                AssertEqual(1, fixture.Launched.Count, "one agent in the worktree");

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                Mission running = (await db.Missions.ReadAsync(pending.Id).ConfigureAwait(false))!;
                AssertEqual(1, fixture.Launched.Count, "still one agent after the launch is stored");
                AssertEqual(0, fixture.Stopped.Count);
                AssertEqual(1, running.StallRecoveryAttempts, "no attempt is spent");
                AssertEqual(0, await CountEventsAsync(db, pending.Id, "captain.stalled").ConfigureAwait(false), "no stall is recorded");

                fixture.Admiral.Time = ClockAt(running.StartedUtc!.Value.AddMinutes(settings.StallThresholdMinutes - 1));
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(0, fixture.Stopped.Count, "silence under the threshold is no stall");
                fixture.Admiral.Time = ClockAt(running.StartedUtc!.Value.AddMinutes(settings.StallThresholdMinutes).AddSeconds(30));
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(1, fixture.Stopped.Count, "a real stall is found within the threshold");
                AssertEqual(2, fixture.Launched.Count, "and recovered");
                fixture.Admiral.Time = ClockAt(DateTime.UtcNow);
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(2, fixture.Launched.Count, "once");
            }));

            cases.Add(CaseAsync("old_copy_of_the_captain_does_not_skip_the_stop", "A check that began before the process id was stored judges the stored run, and stops its agent before another is launched", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                foreach (bool stalled in new[] { false, true })
                {
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, CreateSettings(), DateTime.UtcNow.AddMinutes(-139)).ConfigureAwait(false);
                    Mission stored = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    stored.StallRecoveryAttempts = 1;
                    stored.StartedUtc = stalled ? DateTime.UtcNow.AddMinutes(-30) : DateTime.UtcNow;
                    await testDb.Driver.Missions.UpdateAsync(stored).ConfigureAwait(false);
                    Captain before = (await testDb.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!;
                    stored.ProcessId = null;
                    before = before.ForMission(stored);
                    List<int?> stops = new List<int?>();
                    fixture.Captains.OnStopAgent = (Captain c) => { stops.Add(c.ProcessId); return Task.CompletedTask; };

                    await fixture.Admiral.CaptainHealth.HealthCheckCaptainAsync(before, CancellationToken.None).ConfigureAwait(false);

                    AssertEqual(stalled ? 1 : 0, fixture.Launched.Count, "relaunched only when really stalled");
                    AssertEqual(stalled ? 1 : 0, stops.Count, "the running agent is stopped first");
                    if (stalled) AssertEqual<int?>(Environment.ProcessId, stops[0], "the stop names the stored process");
                }
            }));

            cases.Add(CaseAsync("unconfirmed_earlier_agent_blocks_the_relaunch", "An agent whose process id was never stored, or whose stop is refused, is not replaced: recovery waits with a reason", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                foreach (bool processStored in new[] { false, true })
                {
                    string note = "process stored " + processStored;
                    ArmadaSettings settings = CreateSettings();
                    settings.MaxRecoveryAttempts = 2;
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-139)).ConfigureAwait(false);
                    if (processStored)
                        fixture.Captains.OnStopAgent = (Captain c) => throw new InvalidOperationException("the agent did not confirm");
                    else
                    {
                        Mission launched = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                        launched.Status = MissionStatusEnum.Assigned;
                        launched.ProcessId = null;
                        launched.StartedUtc = null;
                        launched.StallRecoveryAttempts = 1;
                        launched.LaunchIntentUtc = DateTime.UtcNow.AddMinutes(-1);
                        await testDb.Driver.Missions.UpdateAsync(launched).ConfigureAwait(false);
                        await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                        AssertEqual(0, await CountEventsAsync(testDb.Driver, launched.Id, "captain.stop_unconfirmed").ConfigureAwait(false), "a launch of a minute ago is left alone");
                    }

                    // Past the threshold, and again past every backoff and the recovery limit.
                    for (int hour = 1; hour <= 5; hour++)
                    {
                        fixture.Admiral.Time = ClockAt(DateTime.UtcNow.AddHours(hour));
                        await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    }

                    Mission waiting = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    AssertEqual(0, fixture.Launched.Count, "nothing is launched, " + note);
                    AssertFalse(MissionStateMachine.IsTerminalOrPostWork(waiting.Status), "the mission keeps its captain and dock, " + note);
                    AssertEqual(fixture.Captain.Id, waiting.CaptainId);
                    AssertContains("not confirmed", waiting.FailureReason ?? "", note);
                    AssertEqual(1, await CountEventsAsync(testDb.Driver, waiting.Id, "captain.stop_unconfirmed").ConfigureAwait(false), "told once, " + note);
                }
            }));

            foreach (string exit in new[] { "crash", "transient", "unclassified" })
            {
                string kind = exit;
                cases.Add(CaseAsync("exit_being_handled_is_no_stall_" + kind, "A health check while the exit of a quiet agent is handled (" + kind + ") finds no stall and launches nothing beside the exit handler", TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver db = testDb.Driver;
                    ArmadaSettings settings = CreateSettings();
                    settings.MaxRecoveryAttempts = 3;
                    settings.UnclassifiedResumeLimit = 1;
                    settings.TransientResumeDelaySeconds = 0;
                    StallTestFixture fixture = await QuietToolWaitAsync(db, settings).ConfigureAwait(false);
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(0, fixture.Stopped.Count, "a long tool call is no stall while the agent runs");

                    int checks = 0;
                    int running = 0;
                    int most = 0;
                    TaskCompletionSource second = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    fixture.Captains.OnLaunchAgent = async (Captain c, Mission m, Dock d) =>
                    {
                        lock (fixture.Launched) fixture.Launched.Add(c.Id);
                        most = Math.Max(most, Interlocked.Increment(ref running));
                        if (running > 1) second.TrySetResult();
                        await Task.WhenAny(second.Task, Task.Delay(500)).ConfigureAwait(false);
                        Interlocked.Decrement(ref running);
                        return 4242 + fixture.Launched.Count;
                    };
                    Task during = Task.CompletedTask;
                    fixture.Admiral.Missions.OnTakeMissionTelemetry = _ =>
                    {
                        // The exit is claimed and the resume has not begun: the stored mission has no process id.
                        if (Interlocked.Increment(ref checks) > 1) return null;
                        AssertNull(db.Missions.ReadAsync(fixture.Mission.Id).GetAwaiter().GetResult()!.ProcessId, "the exit is claimed");
                        during = Task.Run(() => fixture.Admiral.HealthCheckAsync());
                        during.Wait(TimeSpan.FromMilliseconds(1500));
                        return null;
                    };

                    RuntimeExitInfo ended = kind == "crash" ? RuntimeFailureClassifier.Decide(-1, null)
                        : new RuntimeExitInfo { ExitCode = 1, FailureKind = kind == "transient" ? RuntimeFailureKindEnum.Transient : RuntimeFailureKindEnum.Unclassified };
                    await fixture.Admiral.HandleProcessExitAsync(Environment.ProcessId, ended, fixture.Captain.Id, fixture.Mission.Id).ConfigureAwait(false);
                    await during.ConfigureAwait(false);

                    Mission after = (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    bool resumed = kind != "unclassified";
                    AssertTrue(checks >= 1, "the health check ran while the exit was handled");
                    AssertEqual(0, await CountEventsAsync(db, after.Id, "captain.stalled").ConfigureAwait(false), "no stall is recorded");
                    AssertEqual(resumed ? 1 : 0, fixture.Launched.Count, "only the exit handler decides what runs next");
                    AssertEqual(resumed ? 1 : 0, most, "never two agents in one dock");
                    AssertEqual(resumed ? MissionStatusEnum.InProgress : MissionStatusEnum.Failed, after.Status, after.FailureReason);
                    if (!resumed) return;

                    // The hold ends with the handler: a real stall of the new agent is found and recovered once.
                    AssertEqual<int?>(4243, after.ProcessId);
                    fixture.Processes.ToolWaitStartedUtc = null;
                    fixture.Admiral.Time = ClockAt(DateTime.UtcNow.AddMinutes(settings.StallThresholdMinutes + 1));
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(1, fixture.Stopped.Count, "a real stall is still found");
                    AssertEqual(2, fixture.Launched.Count, "and recovered once");
                }));
            }

            cases.Add(CaseAsync("exit_of_one_mission_does_not_hide_another", "While the exit of one mission is handled, the silent other mission of the same captain is still stopped and recovered once", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                StallTestFixture fixture = await QuietToolWaitAsync(db, ExitSettings()).ConfigureAwait(false);
                Captain owner = (await db.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!;
                owner.MaxConcurrency = 2;
                await db.Captains.UpdateAsync(owner, updateConcurrency: true).ConfigureAwait(false);
                const int silentProcess = 777001;
                Mission silent = await db.Missions.CreateAsync(new Mission("Silent beside an exit") { VesselId = fixture.Mission.VesselId }).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(owner.Id, silent.Id, fixture.Mission.DockId).ConfigureAwait(false), "the captain takes a second mission");
                silent = (await db.Missions.ReadAsync(silent.Id).ConfigureAwait(false))!;
                silent.Status = MissionStatusEnum.InProgress;
                silent.CaptainId = owner.Id;
                silent.DockId = fixture.Mission.DockId;
                silent.ProcessId = silentProcess;
                silent.StartedUtc = DateTime.UtcNow.AddMinutes(-30);
                silent.LastHeartbeatUtc = DateTime.UtcNow.AddMinutes(-20);
                await db.Missions.UpdateAsync(silent).ConfigureAwait(false);
                fixture.Processes.ToolWaitStartedUtc = processId => processId == silentProcess ? null : DateTime.UtcNow.AddMinutes(-20);
                List<string> launched = new List<string>();
                List<int?> stopped = new List<int?>();
                fixture.Captains.OnStopAgent = (Captain c) => { lock (stopped) stopped.Add(c.ProcessId); return Task.CompletedTask; };
                fixture.Captains.OnLaunchAgent = (Captain c, Mission m, Dock d) => { lock (launched) { launched.Add(m.Id); return Task.FromResult(4242 + launched.Count); } };
                string duringExit = "";
                await HandleExitWithAsync(fixture, default, async () =>
                {
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    lock (launched) duringExit = String.Join(",", launched);
                }).ConfigureAwait(false);

                AssertEqual(silent.Id, duringExit, "only the silent mission is recovered while the other one's exit is handled");
                AssertEqual(silentProcess.ToString(), String.Join(",", stopped), "only the silent agent is stopped");
                AssertEqual(silent.Id + "," + fixture.Mission.Id, String.Join(",", launched), "the exit handler then relaunches its own mission once");
                AssertEqual(1, await CountEventsAsync(db, silent.Id, "captain.stalled").ConfigureAwait(false));
                AssertEqual(0, await CountEventsAsync(db, fixture.Mission.Id, "captain.stalled").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("second_exit_callback_keeps_the_hold", "A second callback for the same exit that returns early does not end the hold of the one still at work", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                StallTestFixture fixture = await QuietToolWaitAsync(db, ExitSettings()).ConfigureAwait(false);
                int beside = -1;
                await HandleExitWithAsync(fixture, default, async () =>
                {
                    await fixture.Admiral.HandleProcessExitAsync(Environment.ProcessId, -1, fixture.Captain.Id, fixture.Mission.Id).ConfigureAwait(false);
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    beside = fixture.Launched.Count;
                }).ConfigureAwait(false);

                AssertEqual(0, beside, "neither the second callback nor the health check launches");
                AssertEqual(1, fixture.Launched.Count, "the first callback relaunches once");
                AssertEqual(0, await CountEventsAsync(db, fixture.Mission.Id, "captain.stalled").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("cancelled_exit_handling_ends_the_hold", "A mission whose exit handling was cancelled after the claim is not held for good: the next health check recovers it once", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                StallTestFixture fixture = await QuietToolWaitAsync(db, ExitSettings()).ConfigureAwait(false);
                using CancellationTokenSource stopping = new CancellationTokenSource();
                bool cancelled = false;
                try { await HandleExitWithAsync(fixture, stopping.Token, () => { stopping.Cancel(); return Task.CompletedTask; }).ConfigureAwait(false); }
                catch (OperationCanceledException) { cancelled = true; }
                AssertTrue(cancelled, "the handling was cancelled");
                AssertEqual(0, fixture.Launched.Count, "before it launched anything");
                AssertNull((await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.ProcessId, "and after it claimed the exit");

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(1, fixture.Launched.Count, "the mission is recovered once");
                AssertEqual<int?>(4242, (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.ProcessId);
            }));

            cases.Add(CaseAsync("exit_that_beats_the_stop_is_handled_once", "An agent that ends by itself while its stall is acted on is relaunched by its exit handler only", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                ArmadaSettings settings = CreateSettings();
                settings.MaxRecoveryAttempts = 3;
                StallTestFixture fixture = await StallTestFixture.CreateAsync(db, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                fixture.Processes.Tracked = _ => true;
                using ManualResetEventSlim claimed = new ManualResetEventSlim(false);
                using ManualResetEventSlim goOn = new ManualResetEventSlim(false);
                fixture.Admiral.Missions.OnTakeMissionTelemetry = _ => { claimed.Set(); goOn.Wait(TimeSpan.FromSeconds(30)); return null; };
                Task handling = Task.CompletedTask;
                fixture.Captains.OnStopAgent = (Captain c) =>
                {
                    fixture.Stopped.Add(c.Id);
                    handling = Task.Run(() => fixture.Admiral.HandleProcessExitAsync(Environment.ProcessId, -1, fixture.Captain.Id, fixture.Mission.Id));
                    AssertTrue(claimed.Wait(TimeSpan.FromSeconds(30)), "the exit is claimed");
                    return Task.CompletedTask;
                };

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                int beside = fixture.Launched.Count;
                goOn.Set();
                await handling.ConfigureAwait(false);

                AssertEqual(1, fixture.Stopped.Count);
                AssertEqual(0, beside, "the stall recovery leaves the mission to the exit handler");
                AssertEqual(1, fixture.Launched.Count, "which relaunches it once");
                AssertEqual<int?>(4242, (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.ProcessId);
            }));

            cases.Add(CaseAsync("local_agent_that_survives_the_kill_is_not_replaced", "A local agent that lives on after the stop holds the stall recovery; once it has really ended, it is replaced once", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                ArmadaSettings settings = CreateSettings();
                settings.MaxRecoveryAttempts = 3;
                LoggingModule logging = LocalLogging.Create();
                StallTestFixture fixture = await StallTestFixture.CreateAsync(db, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                TestAgentRuntime runtime = new TestAgentRuntime(logging) { KillOverride = _ => { } };
                AgentRuntimeFactory runtimes = new AgentRuntimeFactory(logging);
                runtimes.Override(fixture.Captain.Runtime, () => runtime);
                AgentLifecycleHandler handler = new AgentLifecycleHandler(logging, db, settings, runtimes, fixture.Admiral, new MessageTemplateService(logging), null, null,
                    (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId) => Task.CompletedTask);
                int graceful = BaseAgentRuntime.GracefulStopTimeoutMs;
                int agent = await runtime.StartStubbornAsync().ConfigureAwait(false);
                try
                {
                    BaseAgentRuntime.GracefulStopTimeoutMs = 200;
                    AssertTrue(Armada.Core.ProcessSupervisor.TryReadStartTimeUtc(agent, out DateTime started), "start time readable");
                    Mission mission = (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                    mission.ProcessId = agent;
                    await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                    AssertTrue(await db.Missions.SetProcessLaunchAsync(mission.Id, agent, started).ConfigureAwait(false), "launch recorded");
                    fixture.Processes.Tracked = _ => true;
                    fixture.Captains.OnStopAgent = handler.HandleStopAgentAsync;

                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    Mission waiting = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertTrue(await runtime.IsRunningAsync(agent).ConfigureAwait(false), "the agent lives on");
                    AssertEqual(0, fixture.Launched.Count, "nothing is launched beside it");
                    AssertContains("not confirmed", waiting.FailureReason ?? "");
                    AssertEqual<int?>(agent, waiting.ProcessId);

                    runtime.KillOverride = null;
                    fixture.Admiral.Time = ClockAt(DateTime.UtcNow.AddMinutes(2));
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertFalse(await runtime.IsRunningAsync(agent).ConfigureAwait(false), "the next stop ends it");
                    AssertEqual(1, fixture.Launched.Count, "and the mission is recovered once");
                }
                finally
                {
                    BaseAgentRuntime.GracefulStopTimeoutMs = graceful;
                    runtime.KillOverride = null;
                    await runtime.StopAsync(agent, new CancellationToken(true)).ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("recovery_leaves_an_agent_it_did_not_stop", "A recovery asked for an earlier process launches nothing once the mission has another one", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, CreateSettings(), DateTime.UtcNow).ConfigureAwait(false);
                fixture.Captain.ProcessId = 999999;
                await fixture.Captains.TryRecoverAsync(fixture.Captain, RecoveryCauseEnum.ModelTimeout).ConfigureAwait(false);
                Mission kept = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(0, fixture.Launched.Count, "the running agent stays alone");
                AssertEqual<int?>(Environment.ProcessId, kept.ProcessId);
                AssertEqual(0, kept.StallRecoveryAttempts, "no attempt is spent");
            }));

            cases.Add(CaseAsync("refused_relaunch_waits_a_full_threshold", "A relaunch that the Harbor policy refused is tried again after the threshold, not on the next check", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = CreateSettings();
                StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-139)).ConfigureAwait(false);
                fixture.Processes.Tracked = _ => true;
                bool refuse = true;
                int asked = 0;
                fixture.Captains.OnLaunchAgent = (Captain c, Mission m, Dock d) =>
                {
                    asked++;
                    if (refuse) throw new HarborLaunchUnavailableException(null, true, "no Harbor");
                    return Task.FromResult(4242);
                };
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(1, asked, "the relaunch is refused");
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(1, asked, "the time before the refused relaunch does not count again");
                refuse = false;
                fixture.Admiral.Time = ClockAt(DateTime.UtcNow.AddMinutes(settings.StallThresholdMinutes + 1));
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(2, asked, "it is tried again after the threshold");
                AssertEqual<int?>(4242, (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.ProcessId);
            }));

            cases.Add(CaseAsync("each_mission_of_a_captain_is_judged_alone", "Of two missions of one captain, only the silent one is recovered; the one just launched with an old heartbeat is left alone", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                StallTestFixture fixture = await StallTestFixture.CreateAsync(db, CreateSettings(), DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                Captain owner = (await db.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!;
                owner.MaxConcurrency = 2;
                await db.Captains.UpdateAsync(owner, updateConcurrency: true).ConfigureAwait(false);
                Mission fresh = await db.Missions.CreateAsync(new Mission("Just launched") { VesselId = fixture.Mission.VesselId, StallRecoveryAttempts = 1, LastHeartbeatUtc = DateTime.UtcNow.AddMinutes(-139) }).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(owner.Id, fresh.Id, fixture.Mission.DockId).ConfigureAwait(false), "the captain takes a second mission");
                fresh = (await db.Missions.ReadAsync(fresh.Id).ConfigureAwait(false))!;
                fresh.Status = MissionStatusEnum.InProgress;
                fresh.CaptainId = owner.Id;
                fresh.DockId = fixture.Mission.DockId;
                fresh.ProcessId = Environment.ProcessId;
                fresh.StartedUtc = DateTime.UtcNow;
                await db.Missions.UpdateAsync(fresh).ConfigureAwait(false);
                List<string?> launched = new List<string?>();
                fixture.Captains.OnLaunchAgent = (Captain c, Mission m, Dock d) => { launched.Add(m.Id); return Task.FromResult(4242); };

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                AssertEqual(fixture.Mission.Id, String.Join(",", launched), "only the silent mission is recovered");
                AssertEqual(1, fixture.Stopped.Count);
                AssertEqual<int?>(Environment.ProcessId, (await db.Missions.ReadAsync(fresh.Id).ConfigureAwait(false))!.ProcessId, "the other agent goes on");
            }));

            cases.Add(CaseAsync("launch_that_reports_late_is_monitored_again", "An agent whose process id arrives after its launch was held works on; a later real stall stops it and is recovered once", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                ArmadaSettings settings = CreateSettings();
                settings.MaxRecoveryAttempts = 3;
                StallTestFixture fixture = await StallTestFixture.CreateAsync(db, settings, DateTime.UtcNow.AddMinutes(-139)).ConfigureAwait(false);
                await RequeueAsync(db, fixture).ConfigureAwait(false);
                fixture.Processes.Tracked = _ => true;
                int launches = 0;
                fixture.Captains.OnLaunchAgent = async (Captain c, Mission m, Dock d) =>
                {
                    if (++launches == 1)
                    {
                        for (int minutes = 11; minutes <= 41; minutes += 15)
                        {
                            fixture.Admiral.Time = ClockAt(DateTime.UtcNow.AddMinutes(minutes));
                            await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                        }
                        AssertEqual(1, await CountEventsAsync(db, m.Id, "captain.stop_unconfirmed").ConfigureAwait(false), "the recovery waits with one report");
                        AssertEqual(1, launches, "and launches nothing");
                        fixture.Admiral.Time = ClockAt(DateTime.UtcNow);
                    }
                    return 4242 + launches;
                };
                Mission pending = (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                Vessel vessel = (await db.Vessels.ReadAsync(pending.VesselId!).ConfigureAwait(false))!;
                AssertTrue(await fixture.Admiral.Missions.TryAssignAsync(pending, vessel).ConfigureAwait(false), "the launch ends well after all");

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                Mission running = (await db.Missions.ReadAsync(pending.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.InProgress, running.Status);
                AssertEqual<int?>(4243, running.ProcessId, "the late process id is stored");
                AssertEqual(1, launches, "the agent goes on alone");

                fixture.Admiral.Time = ClockAt(running.StartedUtc!.Value.AddMinutes(settings.StallThresholdMinutes).AddSeconds(30));
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                Mission recovered = (await db.Missions.ReadAsync(pending.Id).ConfigureAwait(false))!;
                AssertEqual(1, fixture.Stopped.Count, "a real stall stops the agent first");
                AssertEqual(2, launches, "and recovers the mission once; status " + recovered.Status + ", attempts " + recovered.StallRecoveryAttempts + ", " + recovered.FailureReason);
                AssertEqual<int?>(4244, recovered.ProcessId);
            }));

            cases.Add(CaseAsync("launching_mission_beside_a_silent_one", "Of two missions of one captain, the one whose launch is under way is left alone while the silent one waits for its stop and is then recovered once", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                StallTestFixture fixture = await StallTestFixture.CreateAsync(db, CreateSettings(), DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                fixture.Processes.Tracked = _ => true;
                Captain owner = (await db.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!;
                owner.MaxConcurrency = 2;
                await db.Captains.UpdateAsync(owner, updateConcurrency: true).ConfigureAwait(false);
                Mission launching = await db.Missions.CreateAsync(new Mission("Being launched") { VesselId = fixture.Mission.VesselId, StallRecoveryAttempts = 1, LastHeartbeatUtc = DateTime.UtcNow.AddMinutes(-139) }).ConfigureAwait(false);
                AssertTrue(await db.Captains.TryClaimAsync(owner.Id, launching.Id, fixture.Mission.DockId).ConfigureAwait(false), "the captain takes a second mission");
                launching = (await db.Missions.ReadAsync(launching.Id).ConfigureAwait(false))!;
                launching.Status = MissionStatusEnum.Assigned;
                launching.CaptainId = owner.Id;
                launching.DockId = fixture.Mission.DockId;
                launching.LaunchIntentUtc = DateTime.UtcNow;
                await db.Missions.UpdateAsync(launching).ConfigureAwait(false);
                List<string?> stops = new List<string?>();
                List<string?> launched = new List<string?>();
                fixture.Captains.OnStopAgent = (Captain c) =>
                {
                    stops.Add(c.Assignment?.Id);
                    if (stops.Count == 1) throw new InvalidOperationException("the agent did not confirm");
                    return Task.CompletedTask;
                };
                fixture.Captains.OnLaunchAgent = (Captain c, Mission m, Dock d) => { launched.Add(m.Id); return Task.FromResult(4242); };

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(0, launched.Count, "nothing is launched while the stop is not confirmed");
                AssertEqual(fixture.Mission.Id, String.Join(",", stops), "only the silent agent is asked to stop, once within the backoff");

                fixture.Admiral.Time = ClockAt(DateTime.UtcNow.AddMinutes(2));
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                fixture.Admiral.Time = ClockAt(DateTime.UtcNow);
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertEqual(fixture.Mission.Id, String.Join(",", launched), "the confirmed stop is followed by one relaunch");
                AssertEqual(2, stops.Count);
                Mission untouched = (await db.Missions.ReadAsync(launching.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Assigned, untouched.Status, "the launch goes on");
                AssertEqual(1, untouched.StallRecoveryAttempts, "and spends nothing");
                AssertEqual(0, await CountEventsAsync(db, launching.Id, "captain.stalled").ConfigureAwait(false));
                AssertEqual(0, await CountEventsAsync(db, launching.Id, "captain.stop_unconfirmed").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("agent_that_outlived_the_admiral_is_judged_by_its_calls", "An agent left from before an Admiral restart is not stalled while it works unseen, its calls count, and silence ends it at the tool limit", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-90)).ConfigureAwait(false);
                    await fixture.OutliveAsync(testDb.Driver, Environment.ProcessId, DateTime.UtcNow.AddMinutes(-90)).ConfigureAwait(false);
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(0, fixture.Stopped.Count, "the silence before the restart does not count");

                    AuthContext run = new AuthContext { MissionId = fixture.Mission.Id, RunTokenId = "rtk_1", MissionCaptainId = fixture.Captain.Id };
                    LoggingModule logging = LocalLogging.Create();
                    RunHeartbeat heartbeat = new RunHeartbeat(testDb.Driver, logging);
                    await heartbeat.TouchAsync(new AuthContext { MissionId = fixture.Mission.Id }).ConfigureAwait(false);
                    AssertTrue((await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.LastHeartbeatUtc < DateTime.UtcNow.AddMinutes(-80), "a person's call is no sign of the run");
                    await heartbeat.TouchAsync(run).ConfigureAwait(false);
                    AssertTrue((await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!.LastHeartbeatUtc > DateTime.UtcNow.AddMinutes(-1), "the run's call is");

                    settings.ToolWaitHardLimitMinutes = 1;
                    settings.StallThresholdMinutes = 1;
                    StallTestFixture hung = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow).ConfigureAwait(false);
                    await hung.OutliveAsync(testDb.Driver, Environment.ProcessId, DateTime.UtcNow).ConfigureAwait(false);
                    SettableTimeProvider clock = new SettableTimeProvider();
                    clock.Advance(DateTimeOffset.UtcNow.AddMinutes(3) - clock.GetUtcNow());
                    hung.Admiral.Time = clock;
                    await hung.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertTrue(hung.Stopped.Contains(hung.Captain.Id), "silence past the limit still ends it");
                }
            }));

            cases.Add(CaseAsync("agent_that_outlived_the_admiral_completes_with_its_result", "The end of such an agent completes the stage when it handed in its result, and is a process exit when it did not", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    foreach (bool handedIn in new[] { true, false })
                    {
                        StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, CreateSettings(), DateTime.UtcNow).ConfigureAwait(false);
                        Mission gone = await fixture.OutliveAsync(testDb.Driver, 999999, DateTime.UtcNow).ConfigureAwait(false);
                        if (handedIn)
                            await testDb.Driver.StageSubmissions.CreateAsync(new StageSubmission { MissionId = gone.Id, AttemptId = HandoffArtifact.AttemptIdFor(gone.Id, gone.StartedUtc) }).ConfigureAwait(false);
                        await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                        Mission after = (await testDb.Driver.Missions.ReadAsync(gone.Id).ConfigureAwait(false))!;
                        AssertEqual(handedIn ? 0 : 1, after.ProcessExitRecoveries, "handed in " + handedIn + ", now " + after.Status);
                        AssertEqual(handedIn ? 0 : 1, fixture.Launched.Count, "relaunched only without a result");
                    }
                }
            }));

            cases.Add(CaseAsync("tool_wait_is_bounded", "Outstanding tools protect quiet work only until the hard limit", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    settings.ToolWaitHardLimitMinutes = 45;
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                    fixture.Processes.ToolWaitStartedUtc = _ => DateTime.UtcNow.AddMinutes(-20);
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(0, fixture.Stopped.Count, "busy child/tool must survive output silence");
                    fixture.Processes.ToolWaitStartedUtc = _ => DateTime.UtcNow.AddMinutes(-46);
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(1, fixture.Stopped.Count, "hung tool must not hold the captain forever");
                }
            }));

            cases.Add(CaseAsync("profile_stall_threshold_applies", "A model profile's stall threshold, or one scaled from its measured speed, replaces the global threshold (RS-8.8)", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                    ModelProfile profile = new ModelProfile();
                    profile.Identity.Runtime = "ApiEndpoint";
                    profile.Timeouts.StallThresholdMinutes = 30;
                    profile = await testDb.Driver.ModelProfiles.CreateAsync(profile, "stall-profile-" + Guid.NewGuid().ToString("N")).ConfigureAwait(false);
                    AssertTrue(await testDb.Driver.ModelProfiles.LinkCaptainAsync(fixture.Captain.Id, profile.Id).ConfigureAwait(false));

                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(0, fixture.Stopped.Count, "20 quiet minutes are under the profile's 30-minute threshold");

                    StallTestFixture measured = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                    ModelProfile slow = new ModelProfile();
                    slow.Identity.Runtime = "ApiEndpoint";
                    slow.Speed.TokensPerSecond = 10;
                    slow = await testDb.Driver.ModelProfiles.CreateAsync(slow, "stall-slow-" + Guid.NewGuid().ToString("N")).ConfigureAwait(false);
                    AssertTrue(await testDb.Driver.ModelProfiles.LinkCaptainAsync(measured.Captain.Id, slow.Id).ConfigureAwait(false));
                    await measured.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(0, measured.Stopped.Count, "a model measured at 10 tokens/s against the reference 30 gets three times the 10-minute threshold");

                    StallTestFixture plain = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                    await plain.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(1, plain.Stopped.Count, "without a profile the global 10-minute threshold applies");
                }
            }));

            cases.Add(CaseAsync("first_output_limit_applies_until_first_output", "Until a mission's first output the profile's first-output time replaces the stall threshold (RS-8.8)", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    settings.MaxRecoveryAttempts = 0;
                    // The fixture's mission started 30 minutes ago; a heartbeat from before the start means no output yet.
                    StallTestFixture waiting = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-31)).ConfigureAwait(false);
                    ModelProfile profile = new ModelProfile();
                    profile.Identity.Runtime = "ApiEndpoint";
                    profile.Timeouts.FirstOutputMinutes = 40;
                    profile = await testDb.Driver.ModelProfiles.CreateAsync(profile, "first-output-" + Guid.NewGuid().ToString("N")).ConfigureAwait(false);
                    AssertTrue(await testDb.Driver.ModelProfiles.LinkCaptainAsync(waiting.Captain.Id, profile.Id).ConfigureAwait(false));
                    await waiting.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(0, waiting.Stopped.Count, "31 minutes without a first output are under the 40-minute first-output limit");

                    StallTestFixture spoke = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                    AssertTrue(await testDb.Driver.ModelProfiles.LinkCaptainAsync(spoke.Captain.Id, profile.Id).ConfigureAwait(false));
                    await spoke.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    AssertEqual(1, spoke.Stopped.Count, "after output the 10-minute stall threshold applies again");

                    profile.Timeouts.FirstOutputMinutes = 20;
                    await testDb.Driver.ModelProfiles.UpdateAsync(profile).ConfigureAwait(false);
                    StallTestFixture late = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-31)).ConfigureAwait(false);
                    AssertTrue(await testDb.Driver.ModelProfiles.LinkCaptainAsync(late.Captain.Id, profile.Id).ConfigureAwait(false));
                    await late.Admiral.HealthCheckAsync().ConfigureAwait(false);
                    Mission failed = (await testDb.Driver.Missions.ReadAsync(late.Mission.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Failed, failed.Status);
                    AssertContains("first-output limit for this model: 20 min", failed.FailureReason!);
                }
            }));

            cases.Add(CaseAsync("tool_wait_protocols", "All four runtime protocols match starts and results without extending deadlines", TestTags.Reliability, () =>
            {
                DateTime now = DateTime.UtcNow;
                foreach (var sample in new[]
                {
                    (AgentRuntimeEnum.ClaudeCode, "{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"tool_use\",\"id\":\"a\",\"name\":\"Bash\"}]}}", "{\"type\":\"user\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"a\",\"is_error\":true}]}}"),
                    (AgentRuntimeEnum.Codex, "{\"type\":\"item.started\",\"item\":{\"type\":\"command_execution\",\"id\":\"a\"}}", "{\"type\":\"item.completed\",\"item\":{\"type\":\"command_execution\",\"id\":\"a\",\"exit_code\":1}}"),
                    (AgentRuntimeEnum.Mux, "{\"eventType\":\"tool_call_proposed\",\"toolCall\":{\"id\":\"a\",\"name\":\"bash\"}}", "{\"eventType\":\"tool_call_completed\",\"toolCallId\":\"a\",\"success\":false}"),
                    (AgentRuntimeEnum.ApiEndpoint, "[tool-lifecycle] {\"id\":\"a\",\"started\":true}", "[tool-lifecycle] {\"id\":\"a\",\"started\":false}")
                })
                {
                    RuntimeToolWaitTracker tracker = new RuntimeToolWaitTracker();
                    tracker.Observe(sample.Item1, "{}", now);
                    tracker.Observe(sample.Item1, "{bad json}", now);
                    tracker.Observe(sample.Item1, "[tool-lifecycle] []", now);
                    AssertNull(tracker.StartedUtc, "minimal or malformed events must not invent work");
                    tracker.Observe(sample.Item1, sample.Item2, now);
                    tracker.Observe(sample.Item1, sample.Item2, now.AddMinutes(5));
                    AssertEqual<DateTime?>(now, tracker.StartedUtc, "duplicate starts cannot renew a hung call");
                    tracker.Observe(sample.Item1, sample.Item2.Replace("\"a\"", "\"b\""), now.AddMinutes(1));
                    tracker.Observe(sample.Item1, sample.Item3, now.AddMinutes(2));
                    AssertEqual<DateTime?>(now.AddMinutes(1), tracker.StartedUtc, "parallel call remains outstanding");
                    tracker.Observe(sample.Item1, sample.Item3.Replace("\"a\"", "\"b\""), now.AddMinutes(3));
                    AssertNull(tracker.StartedUtc, "error results complete tools too");
                }
                AssertTrue(RuntimeToolWaitTracker.IsStalled(now, now.AddMinutes(-11), null, 10, 60));
                AssertFalse(RuntimeToolWaitTracker.IsStalled(now, now.AddMinutes(-10), null, 10, 60));
                AssertFalse(RuntimeToolWaitTracker.IsStalled(now, now.AddMinutes(-20), now.AddMinutes(-59), 10, 60));
                AssertTrue(RuntimeToolWaitTracker.IsStalled(now, now.AddMinutes(-20), now.AddMinutes(-60), 10, 60), "EOF/missing result cannot extend a call beyond the hard limit");
                ArmadaSettings defaults = System.Text.Json.JsonSerializer.Deserialize<ArmadaSettings>("{}")!;
                AssertEqual(60, defaults.ToolWaitHardLimitMinutes);
                defaults.ToolWaitHardLimitMinutes = 90;
                AssertFalse(RuntimeToolWaitTracker.IsStalled(now, now.AddMinutes(-20), now.AddMinutes(-60), 10, defaults.ToolWaitHardLimitMinutes), "explicit configuration takes effect");
                bool rejected = false;
                try { defaults.ToolWaitHardLimitMinutes = 0; } catch (ArgumentOutOfRangeException) { rejected = true; }
                AssertTrue(rejected, "zero hard limit is rejected");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("stalled_dock_retains_edits", "Exhausted stall recovery preserves tracked and untracked work across orphan sweeps", TestTags.Reliability, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = CreateSettings();
                    settings.MaxRecoveryAttempts = 0;
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
                    Dock dock = (await testDb.Driver.Docks.ReadAsync(fixture.Mission.DockId!).ConfigureAwait(false))!;
                    AssertTrue(dock.CreatedUtc < DateTime.UtcNow.AddMinutes(-5), "fixture is old enough to exercise orphan reclamation");
                    Directory.CreateDirectory(dock.WorktreePath!);
                    string file = Path.Combine(dock.WorktreePath!, "uncommitted.txt");
                    await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "init", "-b", dock.BranchName!).ConfigureAwait(false);
                    string tracked = Path.Combine(dock.WorktreePath!, "tracked.txt");
                    File.WriteAllText(tracked, "original");
                    await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "add", "tracked.txt").ConfigureAwait(false);
                    await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-m", "Seed preservation fixture").ConfigureAwait(false);
                    File.WriteAllText(tracked, "uncommitted tracked edits");
                    File.WriteAllText(file, "valuable edits");
                    try
                    {
                        await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                        await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                        Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                        Dock retained = (await testDb.Driver.Docks.ReadAsync(dock.Id).ConfigureAwait(false))!;
                        AssertEqual(MissionFailureKindEnum.StallRecoveryExhausted, mission.FailureKind);
                        AssertEqual(dock.Id, mission.DockId, "mission retains recovery location");
                        AssertTrue(retained.Active, "orphan sweep must not reclaim preserved dock");
                        AssertEqual("valuable edits", File.ReadAllText(file), "untracked work remains byte-for-byte available");
                        AssertEqual("uncommitted tracked edits", File.ReadAllText(tracked));
                        AssertContains("tracked.txt", await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "diff", "--name-only").ConfigureAwait(false));
                    }
                    finally { DirectoryRemoval.Delete(dock.WorktreePath!); }
                }
            }));

            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.WorkProduced, MissionStatusEnum.LandingFailed })
            {
                cases.Add(CaseAsync("unlanded_dock_survives_orphans_" + status, "Orphan sweeps retain an idle captain's unlanded dock in " + status, TestTags.Reliability, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                    ArmadaSettings settings = CreateSettings();
                    StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow.AddMinutes(-20));
                    Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id))!;
                    mission.Status = status;
                    mission.FailureKind = MissionFailureKindEnum.Infra;
                    await testDb.Driver.Missions.UpdateAsync(mission);
                    Captain captain = (await testDb.Driver.Captains.ReadAsync(mission.CaptainId!))!;
                    captain.State = CaptainStateEnum.Idle;
                    captain.Assignment = null;

                    captain.ProcessId = null;
                    await CaptainAssignmentFixture.UpdateAsync(testDb.Driver, captain);
                    Dock dock = (await testDb.Driver.Docks.ReadAsync(mission.DockId!))!;
                    Directory.CreateDirectory(dock.WorktreePath!);
                    string sentinel = Path.Combine(dock.WorktreePath!, "unlanded.txt");
                    await File.WriteAllTextAsync(sentinel, "preserve this work");
                    await fixture.Admiral.HealthCheckAsync();
                    await fixture.Admiral.HealthCheckAsync();
                    AssertTrue(File.Exists(sentinel));
                    AssertTrue((await testDb.Driver.Docks.ReadAsync(dock.Id))!.Active);
                    AssertEqual(status, (await testDb.Driver.Missions.ReadAsync(mission.Id))!.Status);
                }));
            }

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Stalled Captain Recovery", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static ArmadaSettings CreateSettings()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_test_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_test_repos_" + Guid.NewGuid().ToString("N"));
            settings.MaxMissionRuntimeMinutes = 0;
            return settings;
        }

        // An agent in a tool call that has run for twenty minutes, within the tool limit, on a mission recovered once before.
        private static async Task<StallTestFixture> QuietToolWaitAsync(DatabaseDriver db, ArmadaSettings settings)
        {
            StallTestFixture fixture = await StallTestFixture.CreateAsync(db, settings, DateTime.UtcNow.AddMinutes(-20)).ConfigureAwait(false);
            Mission quiet = (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
            quiet.StallRecoveryAttempts = 1;
            await db.Missions.UpdateAsync(quiet).ConfigureAwait(false);
            fixture.Processes.Tracked = _ => true;
            fixture.Processes.ToolWaitStartedUtc = _ => DateTime.UtcNow.AddMinutes(-20);
            return fixture;
        }

        private static ArmadaSettings ExitSettings()
        {
            ArmadaSettings settings = CreateSettings();
            settings.MaxRecoveryAttempts = 3;
            return settings;
        }

        // Handle a crash of the fixture's agent, and run an action once the exit is claimed and the resume has not begun.
        private static async Task HandleExitWithAsync(StallTestFixture fixture, CancellationToken token, Func<Task> whileClaimed)
        {
            int calls = 0;
            Task during = Task.CompletedTask;
            fixture.Admiral.Missions.OnTakeMissionTelemetry = missionId =>
            {
                if (missionId != fixture.Mission.Id || Interlocked.Increment(ref calls) > 1) return null;
                during = Task.Run(whileClaimed);
                AssertTrue(during.Wait(TimeSpan.FromSeconds(30)), "the action ends while the exit is handled");
                return null;
            };
            try { await fixture.Admiral.HandleProcessExitAsync(Environment.ProcessId, -1, fixture.Captain.Id, fixture.Mission.Id, token).ConfigureAwait(false); }
            finally { await during.ConfigureAwait(false); }
            AssertEqual(1, calls, "the action ran while the exit was handled");
        }

        // Give the fixture's mission back to the queue as a requeue does: its heartbeat and its recovery attempts stay stored.
        private static async Task RequeueAsync(DatabaseDriver db, StallTestFixture fixture)
        {
            await db.Captains.TryReleaseFromMissionAsync(fixture.Captain.Id, fixture.Mission.Id).ConfigureAwait(false);
            Mission mission = (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
            mission.Status = MissionStatusEnum.Pending;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.StartedUtc = null;
            mission.StallRecoveryAttempts = 1;
            await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
        }

        private static async Task<int> CountEventsAsync(DatabaseDriver db, string missionId, string eventType)
        {
            List<ArmadaEvent> events = await db.Events.EnumerateByMissionAsync(missionId).ConfigureAwait(false);
            return events.Count(e => e.EventType == eventType);
        }

        private static SettableTimeProvider ClockAt(DateTime utc)
        {
            SettableTimeProvider clock = new SettableTimeProvider();
            clock.Advance(new DateTimeOffset(utc) - clock.GetUtcNow());
            return clock;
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
    }
}
