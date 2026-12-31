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
