namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-4.9: a stage over its time budget, driven through the health check. With an eligible alternative it reroutes
    /// and keeps its branch; a strict pin tiers up; with nothing eligible it is held Blocked for a person; WarnOnly
    /// warns once and keeps running; Fail fails the stage; first-response timeouts on a rerouted stage spend the
    /// model-timeout allowance once; and with nothing set the stage behaves as in 1.6.0. Also the budget clock and the
    /// observed first-response summary.
    /// </summary>
    public sealed class StageOverrunSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.StageOverrun";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("reroute_keeps_branch", "Over budget with an eligible alternative: the slow captain is stopped and excluded, and the stage requeues on its branch", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await OverBudgetAsync(testDb.Driver, StageOverrunActionEnum.RerouteThenTierUp).ConfigureAwait(false);
                Captain alternative = await AddIdleCaptainAsync(testDb.Driver, "alt", CaptainTierEnum.Standard).ConfigureAwait(false);
                Mission before = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(1, fixture.Stopped.Count, "the slow captain's process is stopped");
                // The reroute asks for a dispatch, so the same health pass may already have given the stage to the
                // alternative; either way the slow captain no longer holds it.
                AssertTrue(mission.Status == MissionStatusEnum.Pending || mission.CaptainId == alternative.Id, "the stage waits for or runs on the next captain, not " + mission.Status + " on " + mission.CaptainId);
                AssertFalse(String.Equals(fixture.Captain.Id, mission.CaptainId, StringComparison.Ordinal), "the slow captain no longer holds the stage");
                AssertEqual(1, mission.StageReroutes);
                AssertEqual(before.BranchName, mission.BranchName, "the next captain continues on the same branch");
                AssertContains("Its committed work is on this branch", MissionNotes.Get(mission, MissionNoteKindEnum.Resume) ?? "");
                AssertTrue(mission.StageElapsed(DateTime.UtcNow) < TimeSpan.FromMinutes(1), "the next captain starts with the stage's full budget");
                List<MissionCaptainExclusion> excluded = await testDb.Driver.Missions.ReadCaptainExclusionsAsync(mission.Id).ConfigureAwait(false);
                AssertEqual(1, excluded.Count);
                AssertEqual(fixture.Captain.Id, excluded[0].CaptainId, "the slow captain is excluded from this stage");
                AssertEqual(CaptainStateEnum.Idle, (await testDb.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!.State, "the slow captain is released");
                AssertEqual(0, mission.ModelTimeoutRecoveries, "a reroute spends no recovery allowance");

                StageTimeEventPayload payload = await PayloadAsync(testDb.Driver, mission.Id, "mission.stage_rerouted").ConfigureAwait(false);
                AssertEqual(StageOverrunTriggerEnum.Budget, payload.Trigger);
                AssertEqual(StageTimeSourceEnum.Stage, payload.StageBudgetSource, "the event names the level the budget came from");
                AssertEqual(fixture.Captain.Id, payload.FromCaptainId);
                AssertEqual(alternative.Name, payload.ToCaptainName);
                AssertTrue(payload.ElapsedMinutes >= 25, "the event records the time the slow captain used");
                AssertTrue(await HasEventAsync(testDb.Driver, mission.Id, "mission.stage_over_budget").ConfigureAwait(false), "the overrun itself is recorded");

                // 1.7.0 matrix: with the clock carried over, every captain the stage moved to was over budget at its first
                // health check, and the stage ran out of captains in seconds.
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                Mission next = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(1, next.StageReroutes, "the next captain is not rerouted the moment it starts");
                AssertTrue(next.Status != MissionStatusEnum.Blocked, "the stage is not held while the next captain has its budget");
            }));

            cases.Add(CaseAsync("reroute_excludes_slow_captain_from_routing", "After a reroute the router never offers the stage to the captain it was taken from", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await OverBudgetAsync(testDb.Driver, StageOverrunActionEnum.RerouteThenTierUp).ConfigureAwait(false);
                await AddIdleCaptainAsync(testDb.Driver, "alt", CaptainTierEnum.Standard).ConfigureAwait(false);
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                StageRerouteOptions again = await fixture.Admiral.Missions.EvaluateRerouteAsync(mission, "cpt_none").ConfigureAwait(false);
                AssertTrue(again.AlternativeEligible, "the other captain is still eligible");
                AssertFalse(String.Equals(again.AlternativeCaptainName, fixture.Captain.Name, StringComparison.Ordinal), "the excluded captain is never the alternative");
            }));

            cases.Add(CaseAsync("strict_pin_never_moves", "A stage strictly pinned to the slow captain is not rerouted or tiered up to another model; it is held for a person", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await OverBudgetAsync(testDb.Driver, StageOverrunActionEnum.RerouteThenTierUp, pinStrict: true).ConfigureAwait(false);
                await AddIdleCaptainAsync(testDb.Driver, "premium", CaptainTierEnum.Premium).ConfigureAwait(false);
                await AddIdleCaptainAsync(testDb.Driver, "standard", CaptainTierEnum.Standard).ConfigureAwait(false);

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(0, mission.StageReroutes, "a strict pin is never rerouted");
                AssertEqual(0, mission.TierUpCount, "a strict pin keeps its model, as MissionTierUpService requires");
                AssertEqual(MissionStatusEnum.Blocked, mission.Status, "the stage waits for a person to extend, re-pin or cancel");
                AssertEqual(MissionFailureKindEnum.MaxRuntimeExceeded, mission.FailureKind);
                AssertFalse(await HasEventAsync(testDb.Driver, mission.Id, "mission.stage_rerouted").ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("overrun_decision_table", "The overrun decision reroutes when it can, tiers up when it cannot, and holds when neither is possible", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, CreateSettings(), DateTime.UtcNow).ConfigureAwait(false);
                DateTime now = DateTime.UtcNow;
                Mission mission = new Mission("decide") { StageBudgetMinutes = 20, StageElapsedMs = (long)TimeSpan.FromMinutes(21).TotalMilliseconds };
                StageTimeSettings reroute = StageTimeResolver.Resolve(new ArmadaSettings(), mission, null, null, null);
                AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, reroute.OverrunAction, "the server default");
                StageRerouteOptions free = new StageRerouteOptions { AlternativeEligible = true, AlternativeCaptainName = "alt" };
                StageRerouteOptions none = new StageRerouteOptions();
                StageRerouteOptions strict = new StageRerouteOptions { Strict = true, AlternativeEligible = true };
                AssertEqual(WorkRecoveryActionEnum.Reroute, fixture.Admiral.WorkRecovery.DecideOverrun(mission, reroute, StageOverrunTriggerEnum.Budget, free, true, now).Action);
                AssertEqual(WorkRecoveryActionEnum.TierUp, fixture.Admiral.WorkRecovery.DecideOverrun(mission, reroute, StageOverrunTriggerEnum.Budget, none, true, now).Action);
                AssertEqual(WorkRecoveryActionEnum.TierUp, fixture.Admiral.WorkRecovery.DecideOverrun(mission, reroute, StageOverrunTriggerEnum.Budget, strict, true, now).Action, "strict skips the reroute");
                AssertEqual(WorkRecoveryActionEnum.HoldForPerson, fixture.Admiral.WorkRecovery.DecideOverrun(mission, reroute, StageOverrunTriggerEnum.Budget, none, false, now).Action);
                StageOverrunVerdict verdict = fixture.Admiral.WorkRecovery.DecideOverrun(mission, reroute, StageOverrunTriggerEnum.Budget, none, false, now);
                AssertEqual("over its 20 min budget (Stage) after 21 min", verdict.Reason);
                mission.StageOverrunAction = StageOverrunActionEnum.WarnOnly;
                AssertEqual(WorkRecoveryActionEnum.NoAction, fixture.Admiral.WorkRecovery.DecideOverrun(mission, StageTimeResolver.Resolve(new ArmadaSettings(), mission, null, null, null), StageOverrunTriggerEnum.Budget, free, true, now).Action);
                mission.StageOverrunAction = StageOverrunActionEnum.Fail;
                AssertEqual(WorkRecoveryActionEnum.Fail, fixture.Admiral.WorkRecovery.DecideOverrun(mission, StageTimeResolver.Resolve(new ArmadaSettings(), mission, null, null, null), StageOverrunTriggerEnum.Budget, free, true, now).Action);
                mission.StageOverrunAction = null;
                mission.FirstResponseTimeouts = 2;
                mission.StageFirstResponseTimeoutMs = 300000;
                StageOverrunVerdict slowStart = fixture.Admiral.WorkRecovery.DecideOverrun(mission, StageTimeResolver.Resolve(new ArmadaSettings(), mission, null, null, null), StageOverrunTriggerEnum.FirstResponse, free, true, now);
                AssertEqual("no first response in 300 s, 2 times", slowStart.Reason);
            }));

            cases.Add(CaseAsync("nothing_eligible_holds_blocked", "With no other captain and no higher tier the stage is held Blocked for a person", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await OverBudgetAsync(testDb.Driver, StageOverrunActionEnum.RerouteThenTierUp).ConfigureAwait(false);

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(1, fixture.Stopped.Count, "the process is stopped");
                AssertEqual(MissionStatusEnum.Blocked, mission.Status, "the stage waits for a person");
                AssertEqual(MissionFailureKindEnum.MaxRuntimeExceeded, mission.FailureKind);
                AssertContains("over its 20 min budget", mission.FailureReason ?? "");
                AssertNull(mission.CaptainId);
                AssertEqual(CaptainStateEnum.Idle, (await testDb.Driver.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!.State, "the captain is released");
            }));

            cases.Add(CaseAsync("warn_only_keeps_running_and_warns_once", "WarnOnly records the overrun once per running segment and leaves the stage running", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await OverBudgetAsync(testDb.Driver, StageOverrunActionEnum.WarnOnly).ConfigureAwait(false);

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(0, fixture.Stopped.Count, "nothing is stopped");
                AssertEqual(MissionStatusEnum.InProgress, mission.Status);
                AssertEqual(fixture.Captain.Id, mission.CaptainId);
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false);
                AssertEqual(1, events.Count(e => e.EventType == "mission.stage_over_budget"), "one warning, not one per health pass");
            }));

            cases.Add(CaseAsync("fail_fails_the_stage", "Fail stops the attempt and fails the stage with MaxRuntimeExceeded", TestTags.Reliability, async () =>
            {
                using MeasurementLog measured = new MeasurementLog("armada.missions.runtime_exceeded");
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await OverBudgetAsync(testDb.Driver, StageOverrunActionEnum.Fail).ConfigureAwait(false);
                await AddIdleCaptainAsync(testDb.Driver, "alt", CaptainTierEnum.Standard).ConfigureAwait(false);

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(1, fixture.Stopped.Count);
                AssertEqual(MissionStatusEnum.Failed, mission.Status);
                AssertEqual(MissionFailureKindEnum.MaxRuntimeExceeded, mission.FailureKind);
                AssertEqual(0, mission.StageReroutes, "Fail never reroutes, even with a captain free");
                AssertTrue(measured.Sum("armada.missions.runtime_exceeded") >= 1, "the overrun is counted");
            }));

            cases.Add(CaseAsync("a_hung_command_is_named", "A stage whose command hangs ends by its budget, and the reason names the command, read from the real process tree", TestTags.Reliability, async () =>
            {
                if (OperatingSystem.IsWindows()) return;
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await OverBudgetAsync(testDb.Driver, StageOverrunActionEnum.Fail).ConfigureAwait(false);
                // The captain runs a shell that waits for a test that never ends.
                using System.Diagnostics.Process hung = System.Diagnostics.Process.Start("/bin/sh", new[] { "-c", "/bin/sh -c 'sleep 4321; true'; true" })!;
                try
                {
                    AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(RunningCommands.Describe(hung.Id)?.StartsWith("sleep 4321 (for ", StringComparison.Ordinal) == true)).ConfigureAwait(false),
                        "the innermost command: " + RunningCommands.Describe(hung.Id));
                    fixture.Processes.RunningWork = id => "still running: " + RunningCommands.Describe(hung.Id);
                    await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);
                }
                finally
                {
                    hung.Kill(true);
                }

                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Failed, mission.Status);
                AssertContains("over its 20 min budget", mission.FailureReason);
                AssertContains("still running: sleep 4321 (for ", mission.FailureReason);
            }));

            cases.Add(CaseAsync("first_response_timeouts_count_once", "First-response timeouts reroute at the configured count and spend the model-timeout allowance once each", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = CreateSettings();
                settings.FirstResponseTimeoutMs = 60000;
                settings.FirstResponseTimeoutsPerOverrun = 2;
                StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow).ConfigureAwait(false);
                await AddIdleCaptainAsync(testDb.Driver, "alt", CaptainTierEnum.Standard).ConfigureAwait(false);
                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                // The first timeout was counted by the exit path (one model-timeout recovery, one first-response timeout).
                mission.ModelTimeoutRecoveries = 1;
                mission.FirstResponseTimeouts = 1;
                await testDb.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
                mission = (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;

                bool handled = await fixture.Admiral.StageOverruns.HandleFirstResponseTimeoutAsync(fixture.Captain, mission, new StageAttemptCapture(), CancellationToken.None).ConfigureAwait(false);

                Mission after = (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertTrue(handled, "the second timeout on the same captain overruns the stage");
                AssertEqual(MissionStatusEnum.Pending, after.Status);
                AssertEqual(1, after.StageReroutes);
                AssertEqual(0, after.FirstResponseTimeouts, "the count starts again on the next captain");
                AssertEqual(1, after.ModelTimeoutRecoveries, "the overrun does not spend the model-timeout allowance a second time");
                StageTimeEventPayload payload = await PayloadAsync(testDb.Driver, mission.Id, "mission.stage_rerouted").ConfigureAwait(false);
                AssertEqual(StageOverrunTriggerEnum.FirstResponse, payload.Trigger);
                AssertEqual(StageTimeSourceEnum.Server, payload.FirstResponseTimeoutSource);
            }));

            cases.Add(CaseAsync("first_response_timeout_below_count_continues", "A first-response timeout below the configured count leaves the exit to ordinary recovery", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = CreateSettings();
                settings.FirstResponseTimeoutMs = 60000;
                settings.FirstResponseTimeoutsPerOverrun = 2;
                StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, settings, DateTime.UtcNow).ConfigureAwait(false);
                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;

                bool handled = await fixture.Admiral.StageOverruns.HandleFirstResponseTimeoutAsync(fixture.Captain, mission, new StageAttemptCapture(), CancellationToken.None).ConfigureAwait(false);

                Mission after = (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertFalse(handled);
                AssertEqual(1, after.FirstResponseTimeouts, "the timeout is counted");
                AssertEqual(MissionStatusEnum.InProgress, after.Status);
                AssertEqual(0, after.StageReroutes);
            }));

            cases.Add(CaseAsync("unset_is_1_6_0", "With no stage time set anywhere a long-running stage is left alone", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                StallTestFixture fixture = await StallTestFixture.CreateAsync(testDb.Driver, CreateSettings(), DateTime.UtcNow).ConfigureAwait(false);
                await AddIdleCaptainAsync(testDb.Driver, "alt", CaptainTierEnum.Standard).ConfigureAwait(false);
                Mission mission = (await testDb.Driver.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
                mission.StageElapsedMs = (long)TimeSpan.FromHours(20).TotalMilliseconds;
                await testDb.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);

                await fixture.Admiral.HealthCheckAsync().ConfigureAwait(false);

                Mission after = (await testDb.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertEqual(0, fixture.Stopped.Count);
                AssertEqual(MissionStatusEnum.InProgress, after.Status);
                AssertEqual(fixture.Captain.Id, after.CaptainId);
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false);
                AssertFalse(events.Exists(e => e.EventType.StartsWith("mission.stage_", StringComparison.Ordinal) && e.EventType != "mission.stage_check"), "no stage time event");
            }));

            cases.Add(CaseAsync("budget_clock_counts_running_time_only", "The budget clock sums running segments across relaunches and stops while the stage waits", TestTags.Positive, () =>
            {
                DateTime t0 = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
                Mission mission = new Mission("clock");
                StageBudgetClock.Apply(mission, MissionStatusEnum.Pending, MissionStatusEnum.Assigned, t0);
                AssertEqual<DateTime?>(t0, mission.StageSegmentStartedUtc);
                StageBudgetClock.Apply(mission, MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, t0.AddMinutes(1));
                AssertEqual<DateTime?>(t0, mission.StageSegmentStartedUtc, "moving between running statuses keeps the segment");
                StageBudgetClock.Apply(mission, MissionStatusEnum.InProgress, MissionStatusEnum.Review, t0.AddMinutes(10));
                AssertEqual(TimeSpan.FromMinutes(10).TotalMilliseconds, (double)mission.StageElapsedMs);
                AssertNull(mission.StageSegmentStartedUtc, "waiting in review does not count");
                AssertEqual(TimeSpan.FromMinutes(10), mission.StageElapsed(t0.AddHours(5)));
                StageBudgetClock.Apply(mission, MissionStatusEnum.Pending, MissionStatusEnum.Assigned, t0.AddHours(5));
                AssertEqual(TimeSpan.FromMinutes(13), mission.StageElapsed(t0.AddHours(5).AddMinutes(3)), "a relaunch adds to the time already spent");
                StageTimeSettings budget = StageTimeResolver.Resolve(new ArmadaSettings { StageBudgetMinutes = 13 }, mission, null, null, null);
                AssertTrue(StageBudgetClock.IsOverBudget(mission, budget, t0.AddHours(5).AddMinutes(3)));
                AssertFalse(StageBudgetClock.IsOverBudget(mission, budget, t0.AddHours(5).AddMinutes(2)));
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("observation_percentiles", "The observed first response reports nearest-rank p50, p95 and max, and nothing without samples", TestTags.Positive, () =>
            {
                List<long> samples = Enumerable.Range(1, 20).Select(i => (long)i * 1000).ToList();
                FirstResponseObservation observed = FirstResponseObservationService.Summarize("cpt_x", "captain", 50, samples);
                AssertEqual(20, observed.Samples);
                AssertEqual<long?>(10000, observed.P50Ms);
                AssertEqual<long?>(19000, observed.P95Ms);
                AssertEqual<long?>(20000, observed.MaxMs);
                FirstResponseObservation empty = FirstResponseObservationService.Summarize("mep_x", "endpoint", 50, new List<long>());
                AssertEqual(0, empty.Samples);
                AssertNull(empty.P50Ms);
                AssertNull(empty.P95Ms);
                AssertEqual("endpoint", empty.SubjectKind);
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Stage overrun (R17-4)", cases: cases);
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

        // A running stage with a 20 minute stage budget that has already spent 25 minutes, on a Standard captain with a
        // fresh heartbeat (so the stall path stays out of the way).
        private static async Task<StallTestFixture> OverBudgetAsync(DatabaseDriver db, StageOverrunActionEnum action, bool pinStrict = false)
        {
            StallTestFixture fixture = await StallTestFixture.CreateAsync(db, CreateSettings(), DateTime.UtcNow).ConfigureAwait(false);
            Captain captain = (await db.Captains.ReadAsync(fixture.Captain.Id).ConfigureAwait(false))!;
            captain.Tier = CaptainTierEnum.Standard;
            await CaptainAssignmentFixture.UpdateAsync(db, captain).ConfigureAwait(false);
            Mission mission = (await db.Missions.ReadAsync(fixture.Mission.Id).ConfigureAwait(false))!;
            mission.StageBudgetMinutes = 20;
            mission.StageOverrunAction = action;
            mission.StageElapsedMs = (long)TimeSpan.FromMinutes(25).TotalMilliseconds;
            mission.Tier = CaptainTierEnum.Standard;
            // The first dispatch named the stage's branch; a later captain continues on it.
            mission.BranchName = "armada/stage-time/" + mission.Id;
            if (pinStrict)
            {
                // A strict captain target is stored with the captain it pins as the requested captain, as dispatch does.
                mission.CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = captain.Id, Strict = true };
                mission.RequestedCaptainId = captain.Id;
            }
            await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
            return fixture;
        }

        private static async Task<Captain> AddIdleCaptainAsync(DatabaseDriver db, string name, CaptainTierEnum tier)
        {
            Captain captain = new Captain(name + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            captain.Tier = tier;
            captain.State = CaptainStateEnum.Idle;
            return await CaptainAssignmentFixture.CreateAsync(db, captain).ConfigureAwait(false);
        }

        private static async Task<bool> HasEventAsync(DatabaseDriver db, string missionId, string type)
        {
            List<ArmadaEvent> events = await db.Events.EnumerateByMissionAsync(missionId).ConfigureAwait(false);
            return events.Exists(e => e.EventType == type);
        }

        private static async Task<StageTimeEventPayload> PayloadAsync(DatabaseDriver db, string missionId, string type)
        {
            List<ArmadaEvent> events = await db.Events.EnumerateByMissionAsync(missionId).ConfigureAwait(false);
            ArmadaEvent? found = events.FirstOrDefault(e => e.EventType == type);
            AssertNotNull(found, type + " is recorded");
            AssertFalse(String.IsNullOrEmpty(found!.Payload), type + " carries a payload");
            return JsonSerializer.Deserialize<StageTimeEventPayload>(found.Payload!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } })!;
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
