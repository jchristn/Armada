namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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
    /// Descriptors for <see cref="MissionRecoveryCoordinator"/> over a live SQLite store. Positive cases
    /// confirm a recoverable failure opens an incident and dispatches a bounded rescue, and that a rescue
    /// success advances the incident Open -&gt; Mitigated -&gt; Closed. Negative cases confirm a non-recoverable
    /// failure opens no incident, a failed rescue re-dispatches until the cap and then leaves the incident
    /// open, and repeated passes never duplicate an incident.
    /// </summary>
    public sealed class MissionRecoveryCoordinatorSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the mission-recovery-coordinator suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("open_reapply_suppresses_rescue", "An open sibling linked to the original prevents another auto-rescue", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission failed = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.TestFail, "test failed").ConfigureAwait(false);
                Mission reapply = await testDb.Driver.Missions.CreateAsync(new Mission("reapply", "same work") { VesselId = vessel.Id, RescueOfMissionId = failed.Id, Status = MissionStatusEnum.InProgress }).ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                await coordinator.MaintainAsync().ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                List<Mission> missions = await testDb.Driver.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
                AssertEqual(2, missions.Count, "no competing rescue is created");
                Incident incident = (await ReadRecoveryIncidentsAsync(new IncidentService(testDb.Driver)).ConfigureAwait(false))[0];
                AssertEqual(0, incident.RecoveryAttempts, "suppression does not spend rescue budget");
            }));

            cases.Add(CaseAsync("operator_recovery_referencing_parent_suppresses_rescue", "An open mission whose brief names the failed mission or its commit prevents another rescue", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission failed = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.LandingConflict, "conflict").ConfigureAwait(false);
                await testDb.Driver.Missions.CreateAsync(new Mission("Land existing work on main", "Recover the work of " + failed.Id + " and land it.") { VesselId = vessel.Id, Status = MissionStatusEnum.InProgress }).ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                await coordinator.MaintainAsync().ConfigureAwait(false);
                List<Mission> missions = await testDb.Driver.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
                AssertEqual(2, missions.Count, "the operator's recovery is the only recovery");
                List<ArmadaEvent> events = await testDb.Driver.Events.EnumerateByMissionAsync(failed.Id).ConfigureAwait(false);
                AssertTrue(events.Exists(e => e.EventType == "mission.rescue_deduplicated"), "the suppression is recorded");
            }));

            cases.Add(CaseAsync("rescue_with_recorded_commit_integrates_it", "A rescue for a mission that left a commit on its branch integrates that commit instead of re-implementing", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission failed = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.LandingConflict, "Cannot integrate current landing target: conflict in a.txt").ConfigureAwait(false);
                failed.Status = MissionStatusEnum.LandingFailed;
                failed.CommitHash = "6add5c4f0a1b2c3d4e5f60718293a4b5c6d7e8f9";
                failed.BranchName = "armada/worker/" + failed.Id;
                await testDb.Driver.Missions.UpdateAsync(failed).ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                await coordinator.MaintainAsync().ConfigureAwait(false);
                Mission rescue = (await testDb.Driver.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false)).Single(m => m.IsRescue);
                AssertContains("Do NOT re-implement", rescue.Description ?? "");
                AssertContains("git merge --no-edit " + failed.CommitHash, rescue.Description ?? "");
                AssertContains(failed.BranchName, rescue.Description ?? "");
                AssertFalse((rescue.Description ?? "").Contains("Re-implement the change correctly", StringComparison.Ordinal), "not the re-implementation brief");
            }));

            cases.Add(CaseAsync("open_same_title_suppresses_rescue", "An open mission with the same title on the same vessel prevents another rescue", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission failed = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.TestFail, "test failed").ConfigureAwait(false);
                Mission reapply = await testDb.Driver.Missions.CreateAsync(new Mission(failed.Title, "same work") { VesselId = vessel.Id, Status = MissionStatusEnum.Pending }).ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                await coordinator.MaintainAsync().ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                List<Mission> missions = await testDb.Driver.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
                AssertEqual(2, missions.Count, "no competing rescue is created");
                Incident incident = (await ReadRecoveryIncidentsAsync(new IncidentService(testDb.Driver)).ConfigureAwait(false))[0];
                AssertEqual(0, incident.RecoveryAttempts, "suppression does not spend rescue budget");
            }));

            cases.Add(CaseAsync("recoverable_failure_opens_incident_and_dispatches_rescue", "A recoverable failure opens an incident and dispatches a rescue", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission failed = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);

                List<Incident> recovery = await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false);
                AssertEqual(1, recovery.Count, "exactly one recovery incident should open");
                Incident incident = recovery[0];
                AssertEqual("Compile", incident.FailureKind, "the incident should record the classified failure kind");
                AssertEqual(failed.Id, incident.MissionId, "the incident should link the failed mission");
                AssertEqual(IncidentStatusEnum.Open, incident.Status, "a fresh recovery incident is Open");
                AssertEqual(1, incident.RecoveryAttempts, "one rescue should be dispatched");
                AssertEqual(1, incident.RescueMissionIds.Count, "one rescue mission should be linked");

                Mission? rescue = await testDb.Driver.Missions.ReadAsync(incident.RescueMissionIds[0]).ConfigureAwait(false);
                AssertNotNull(rescue, "the rescue mission should exist");
                AssertEqual(MissionStatusEnum.Pending, rescue!.Status, "the rescue mission starts Pending for dispatch");
                AssertEqual(failed.Id, rescue.RescueOfMissionId, "the rescue links back to the failed mission");
                AssertTrue(rescue.Title.StartsWith("[Rescue]", StringComparison.Ordinal), "the rescue title is marked");
            }));

            cases.Add(CaseAsync("operate_stage_is_not_rescued", "A failed Operate mission gets no rescue by a Software Engineer, while the same failure of a Build mission does", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission operate = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.TestFail, "docker push exited 1").ConfigureAwait(false);
                operate.EmployeeName = BuiltInEmployeeNames.DevOpsEngineer;
                operate.Duty = DutyEnum.Operate;
                await testDb.Driver.Missions.UpdateAsync(operate).ConfigureAwait(false);
                Mission build = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.TestFail, "tests failed").ConfigureAwait(false);
                build.Title = "Other work";
                await testDb.Driver.Missions.UpdateAsync(build).ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);

                List<Mission> missions = await testDb.Driver.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
                AssertFalse(missions.Exists(m => m.RescueOfMissionId == operate.Id), "nothing repeats the push");
                AssertTrue(missions.Exists(m => m.RescueOfMissionId == build.Id), "the coordinator was at work");
                AssertEqual(MissionStatusEnum.Failed, missions.Single(m => m.Id == operate.Id).Status);
            }));

            cases.Add(CaseAsync("pipeline_and_review_stages_are_not_rescued", "A failed review stage or pipeline stage is not rescued by a standalone Worker that would land beside its pipeline", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission judge = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile)").ConfigureAwait(false);
                judge.EmployeeName = "Judge";
                await testDb.Driver.Missions.UpdateAsync(judge).ConfigureAwait(false);

                Voyage voyage = await testDb.Driver.Voyages.CreateAsync(new Voyage("pipeline")).ConfigureAwait(false);
                Mission stage = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile)").ConfigureAwait(false);
                stage.EmployeeName = "Worker";
                stage.VoyageId = voyage.Id;
                await testDb.Driver.Missions.UpdateAsync(stage).ConfigureAwait(false);
                await testDb.Driver.Missions.CreateAsync(new Mission("[Judge] Review", "Review it") { VesselId = vessel.Id, VoyageId = voyage.Id, EmployeeName = "Judge", DependsOnMissionId = stage.Id, Status = MissionStatusEnum.Cancelled }).ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);

                List<Incident> recovery = await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false);
                AssertEqual(0, recovery.Count, "neither the Judge nor the pipeline Worker is rescued outside its pipeline");
            }));

            cases.Add(CaseAsync("non_recoverable_failure_opens_no_incident", "A non-recoverable failure opens no incident", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.JudgeRejected, "Judge verdict: FAIL").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);

                List<Incident> recovery = await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false);
                AssertEqual(0, recovery.Count, "a judge rejection is not auto-rescued and opens no incident");
            }));

            cases.Add(CaseAsync("rescue_success_mitigates_then_closes", "A rescue success advances the incident Open -> Mitigated -> Closed", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.TestFail, "Definition-of-Done gate failed (TestFail): test phase exited 1").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);
                Incident incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];

                // The rescue lands successfully.
                Mission rescue = (await testDb.Driver.Missions.ReadAsync(incident.RescueMissionIds[0]).ConfigureAwait(false))!;
                rescue.Status = MissionStatusEnum.Complete;
                await testDb.Driver.Missions.UpdateAsync(rescue).ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);
                Incident mitigated = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(IncidentStatusEnum.Mitigated, mitigated.Status, "a landed rescue mitigates the incident");
                Mission resolved = (await testDb.Driver.Missions.ReadAsync(mitigated.MissionId!).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, resolved.Status, "landed rescue clears the original failure");
                AssertContains(rescue.Id, resolved.FailureReason ?? "", "resolution links to the landed rescue");

                await coordinator.MaintainAsync().ConfigureAwait(false);
                Incident closed = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(IncidentStatusEnum.Closed, closed.Status, "a held mitigation closes the incident");
            }));

            cases.Add(CaseAsync("failed_rescue_redispatches_until_cap", "A failed rescue re-dispatches until the cap and then leaves the incident open", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);
                Incident incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(1, incident.RecoveryAttempts, "first rescue dispatched");

                // First rescue fails -> a second rescue should be dispatched (under the cap of 2).
                await FailMissionAsync(testDb, incident.RescueMissionIds[0], MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(2, incident.RecoveryAttempts, "second rescue dispatched under the cap");
                AssertEqual(2, incident.RescueMissionIds.Count, "two rescues linked");
                AssertEqual(IncidentStatusEnum.Open, incident.Status, "incident still open while retrying");

                // Second rescue fails -> the cap is reached; the incident stays open for a human.
                await FailMissionAsync(testDb, incident.RescueMissionIds[1], MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(2, incident.RecoveryAttempts, "no rescue beyond the cap");
                AssertEqual(IncidentStatusEnum.Open, incident.Status, "an exhausted incident is left open for a human");
                AssertContains("exhausted", incident.RecoveryNotes ?? String.Empty, "the incident notes explain the exhausted budget");

                // RS-5.9, AG-5.17: mission.recovery_exhausted is written once, when the budget runs out, keyed by the original mission.
                await coordinator.MaintainAsync().ConfigureAwait(false);
                List<ArmadaEvent> exhausted = await testDb.Driver.Events.EnumerateByTypeAsync(MissionRecoveryCoordinator.RecoveryExhaustedEvent, 10).ConfigureAwait(false);
                AssertEqual(1, exhausted.Count, "one event, not one per failure or per pass");
                AssertEqual(incident.MissionId, exhausted[0].EntityId, "keyed by the original mission, not a captain");
                AssertContains("2 of 2", exhausted[0].Message);
            }));

            cases.Add(CaseAsync("mitigation_reopens_when_rescue_regresses", "A mitigated incident closes only after verification; a landed rescue that later fails reopens it and recovery continues", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.TestFail, "Definition-of-Done gate failed (TestFail): test phase exited 1").ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                Incident incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];

                Mission rescue = (await testDb.Driver.Missions.ReadAsync(incident.RescueMissionIds[0]).ConfigureAwait(false))!;
                rescue.Status = MissionStatusEnum.Complete;
                await testDb.Driver.Missions.UpdateAsync(rescue).ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                AssertEqual(IncidentStatusEnum.Mitigated, (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0].Status);

                // The landed rescue's later handoff fails before the verification pass.
                // Complete is sticky for plain writes; the real handoff path moves it only when it still expects Complete.
                Mission regressed = (await testDb.Driver.Missions.ReadAsync(rescue.Id).ConfigureAwait(false))!;
                regressed.Status = MissionStatusEnum.Failed;
                regressed.FailureReason = "handoff failed";
                AssertTrue(await testDb.Driver.Missions.TryUpdateIfStatusAsync(regressed, new[] { MissionStatusEnum.Complete }).ConfigureAwait(false), "the rescue moves from Complete to Failed");
                await coordinator.MaintainAsync().ConfigureAwait(false);
                incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(IncidentStatusEnum.Open, incident.Status, "a fix that did not hold reopens the incident instead of closing it");
                AssertContains("Verification failed", incident.RecoveryNotes ?? String.Empty);
                AssertContains(rescue.Id + " is Failed", incident.RecoveryNotes ?? String.Empty, "the note names the regressed rescue");

                await coordinator.MaintainAsync().ConfigureAwait(false);
                incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(2, incident.RescueMissionIds.Count, "recovery continues with another rescue under the budget");
                AssertEqual(0, (await testDb.Driver.Events.EnumerateByTypeAsync(MissionRecoveryCoordinator.RecoveryExhaustedEvent, 10).ConfigureAwait(false)).Count, "no mission.recovery_exhausted while budget remains");
            }));

            cases.Add(CaseAsync("second_rescue_excludes_failed_captain_and_carries_memory", "From the second rescue on, the rescue goes to a stronger captain than the one whose rescue failed, and its brief carries that attempt's output tail and hint", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 3 });
                IncidentService incidents = new IncidentService(testDb.Driver);
                Captain qwen = await CaptainAssignmentFixture.CreateAsync(testDb.Driver, new Captain("qwen", AgentRuntimeEnum.ClaudeCode) { Model = "qwen3.8" }).ConfigureAwait(false);
                Captain opus = await CaptainAssignmentFixture.CreateAsync(testDb.Driver, new Captain("opus", AgentRuntimeEnum.ClaudeCode) { Model = "claude-opus-5-5" }).ConfigureAwait(false);
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);
                Incident incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                Mission first = (await testDb.Driver.Missions.ReadAsync(incident.RescueMissionIds[0]).ConfigureAwait(false))!;
                AssertNull(first.RequestedCaptainId, "the first rescue keeps ordinary routing");

                first.CaptainId = qwen.Id;
                first.AgentOutput = new string('x', 3000) + "\nusing key sk-ant-abcdefghijklmnopqrstuv\nerror CS0103: the name 'Foo' does not exist";
                await testDb.Driver.Missions.UpdateAsync(first).ConfigureAwait(false);
                await FailMissionAsync(testDb, first.Id, MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);

                incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                AssertEqual(2, incident.RescueMissionIds.Count, "a second rescue is dispatched");
                Mission second = (await testDb.Driver.Missions.ReadAsync(incident.RescueMissionIds[1]).ConfigureAwait(false))!;
                AssertEqual(opus.Id, second.RequestedCaptainId, "the second rescue goes to the stronger captain");
                AssertEqual(qwen.Id, second.TieredUpFromCaptainId, "the failed captain is recorded");
                AssertEqual(1, second.TierUpCount, "the pin is strict, so the failed captain cannot take it");
                string brief = second.Description ?? String.Empty;
                AssertContains("## Last Failed Attempt", brief, "the brief has the last attempt section");
                AssertContains("Rescue " + first.Id + " by qwen (qwen3.8) failed", brief, "the section names the failed rescue");
                AssertContains("- Failure kind: Compile", brief, "the failure kind is listed");
                AssertContains("error CS0103", brief, "the output tail is included");
                AssertFalse(brief.Contains("sk-ant-abcdefghijklmnopqrstuv", StringComparison.Ordinal), "secrets in the output are redacted");
                AssertFalse(brief.Contains(new string('x', 2001), StringComparison.Ordinal), "the output tail is bounded");
                AssertFalse(brief.Contains("\u2014", StringComparison.Ordinal), "no em-dashes");
            }));

            cases.Add(CaseAsync("orphaned_rescue_is_not_rescued_again", "A failed rescue whose incident is gone opens no new incident, so rescues never spawn rescues", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                // Found live: purging the original mission removed its incident, and each of its two failed rescues then
                // looked like a new failure and got a rescue of its own.
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                for (int i = 0; i < 2; i++)
                {
                    Mission orphan = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.LandingConflict, "Error merging locally").ConfigureAwait(false);
                    // Purging the original cleared RescueOfMissionId (ON DELETE SET NULL); only the rescue flag remains.
                    orphan.Title = "[Rescue] Do the thing";
                    orphan.IsRescue = true;
                    await testDb.Driver.Missions.UpdateAsync(orphan).ConfigureAwait(false);
                }

                await coordinator.MaintainAsync().ConfigureAwait(false);
                AssertEqual(0, (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false)).Count, "a rescue's failure belongs to its own incident");
                List<Mission> all = await testDb.Driver.Missions.EnumerateAsync().ConfigureAwait(false);
                AssertFalse(all.Any(m => m.Title.StartsWith("[Rescue] [Rescue]", StringComparison.Ordinal)), "no rescue of a rescue");
            }));

            cases.Add(CaseAsync("environment_landing_failure_is_not_rescued", "A landing refused by a dirty checkout or unpushed target commits is Infra and is not rescued", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                Mission mission = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Infra, "Error merging locally: Git checkout /repo contains tracked modifications").ConfigureAwait(false);
                mission.Status = MissionStatusEnum.LandingFailed;
                await testDb.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);
                AssertEqual(0, (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false)).Count, "a rescue cannot clean the operator's checkout");
            }));

            cases.Add(CaseAsync("repeated_passes_do_not_duplicate_incident", "Repeated passes never duplicate an incident", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Compile, "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);

                List<Incident> recovery = await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false);
                AssertEqual(1, recovery.Count, "the incident is not duplicated across passes");
                AssertEqual(1, recovery[0].RecoveryAttempts, "no extra rescue while one is still in flight");
            }));

            cases.Add(CaseAsync("reason_text_without_kind_opens_no_incident", "Failure reason text that names a recoverable failure does not open an incident without a recorded kind", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);

                // The old classifier rescued anything whose reason text contained "definition_of_done_compile",
                // "conflict", "crash", "exited", or "timeout", whatever actually happened.
                await CreateFailedMissionAsync(testDb, vessel.Id, null, "definition_of_done_compile: merge conflict, captain exited, timed out").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);

                List<Incident> recovery = await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false);
                AssertEqual(0, recovery.Count, "reason text alone never drives auto-rescue");
            }));

            cases.Add(CaseAsync("judge_rejection_reason_quoting_compile_opens_no_incident", "A judge rejection whose reason quotes a compile failure is not auto-rescued", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings();
                settings.MaxMissionRecoveryAttempts = 2;
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                IncidentService incidents = new IncidentService(testDb.Driver);

                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.JudgeRejected, "Judge verdict: FAIL (definition_of_done_compile crash timeout)").ConfigureAwait(false);

                await coordinator.MaintainAsync().ConfigureAwait(false);

                List<Incident> recovery = await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false);
                AssertEqual(0, recovery.Count, "the recorded kind decides, not the reason text");
            }));

            cases.Add(CaseAsync("long_task_rescue_keeps_prior_stage_handoff", "A rescue brief keeps the first 3000 task characters and the complete prior-stage handoff", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.MaxMissionRecoveryAttempts = 2;
                    MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                    IncidentService incidents = new IncidentService(testDb.Driver);
                    Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);

                    Mission stage = new Mission("Prior stage", "Scoped acceptance criteria");
                    stage.EmployeeName = "Worker";
                    stage.BranchName = "feature/prior-stage";
                    stage.CommitHash = "0123456789abcdef0123456789abcdef01234567";
                    string handoff = PipelineHandoffContext.Build(stage);
                    string taskHead = "task-head-marker";
                    string taskTail = "task-tail-beyond-prefix";
                    string task = taskHead + new string('t', 4000) + taskTail;
                    AssertTrue(task.Length > 3000, "the task prefix is longer than the rescue task budget");
                    AssertFalse(task.Substring(0, 3000).Contains(taskTail, StringComparison.Ordinal), "the task tail sits past the budget");
                    AssertContains("## Prior Stage Output", handoff, "the handoff carries the prior-stage heading");
                    AssertContains("Branch: feature/prior-stage", handoff, "the handoff carries the branch");
                    AssertContains("Commit: 0123456789abcdef0123456789abcdef01234567", handoff, "the handoff carries the commit");
                    AssertContains("list_handoff_artifacts", handoff, "the handoff carries the retrieval instruction");

                    string embedded = await RescueTaskTextAsync(testDb, coordinator, incidents, vessel.Id, task + handoff).ConfigureAwait(false);
                    string expected = task.Substring(0, 3000) + handoff;
                    AssertEqual(expected, embedded, "the rescue keeps the task prefix and the handoff bytes");
                    AssertTrue(embedded.Length <= 3000 + handoff.Length, "the preserved text stays within the task budget plus the handoff");
                    AssertFalse(embedded.Contains(taskTail, StringComparison.Ordinal), "task characters past the budget are omitted");

                    Vessel handoffVessel = new Vessel("handoff-recovery-vessel", "https://github.com/test/handoff.git");
                    handoffVessel.DefaultBranch = "main";
                    handoffVessel = await testDb.Driver.Vessels.CreateAsync(handoffVessel).ConfigureAwait(false);
                    string handoffOnly = await RescueTaskTextAsync(testDb, coordinator, incidents, handoffVessel.Id, handoff).ConfigureAwait(false);
                    AssertEqual(handoff, handoffOnly, "a description that is the handoff keeps that block");
                }
            }));

            cases.Add(CaseAsync("long_task_integration_rescue_keeps_prior_stage_handoff", "An integration rescue brief keeps the first 3000 task characters and the complete prior-stage handoff", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.MaxMissionRecoveryAttempts = 2;
                    MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                    IncidentService incidents = new IncidentService(testDb.Driver);
                    Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);

                    Mission stage = new Mission("Prior stage", "Scoped acceptance criteria");
                    stage.EmployeeName = "Worker";
                    stage.BranchName = "feature/prior-stage";
                    stage.CommitHash = "0123456789abcdef0123456789abcdef01234567";
                    string handoff = PipelineHandoffContext.Build(stage);
                    string taskTail = "integration-task-tail-beyond-prefix";
                    string task = "integration-task-head" + new string('i', 4000) + taskTail;

                    string embedded = await RescueTaskTextAsync(testDb, coordinator, incidents, vessel.Id, task + handoff, withRecordedWork: true).ConfigureAwait(false);
                    AssertEqual(task.Substring(0, 3000) + handoff, embedded, "the integration rescue keeps the task prefix and the handoff bytes");
                    AssertFalse(embedded.Contains(taskTail, StringComparison.Ordinal), "task characters past the budget are omitted");

                    Vessel plainVessel = new Vessel("integration-plain-vessel", "https://github.com/test/plain.git");
                    plainVessel.DefaultBranch = "main";
                    plainVessel = await testDb.Driver.Vessels.CreateAsync(plainVessel).ConfigureAwait(false);
                    string plain = await RescueTaskTextAsync(testDb, coordinator, incidents, plainVessel.Id, task, withRecordedWork: true).ConfigureAwait(false);
                    AssertEqual(task.Substring(0, 3000) + "...(truncated)", plain, "an integration brief without a handoff keeps the existing trim");
                }
            }));

            cases.Add(CaseAsync("long_description_without_handoff_keeps_trim", "A long description without a prior-stage handoff keeps the existing 3000-character trim", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.MaxMissionRecoveryAttempts = 2;
                    MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                    IncidentService incidents = new IncidentService(testDb.Driver);
                    Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);

                    string taskHead = "plain-task-head";
                    string taskTail = "plain-task-tail-beyond-limit";
                    string task = taskHead + new string('p', 4000) + taskTail;
                    AssertTrue(task.Length > 3000, "the description is longer than the rescue task budget");
                    AssertFalse(task.Substring(0, 3000).Contains(taskTail, StringComparison.Ordinal), "the tail sits past the budget");

                    string embedded = await RescueTaskTextAsync(testDb, coordinator, incidents, vessel.Id, task).ConfigureAwait(false);
                    AssertEqual(task.Substring(0, 3000) + "...(truncated)", embedded, "a description without a handoff keeps the existing trim");
                    AssertFalse(embedded.Contains(taskTail, StringComparison.Ordinal), "characters past the budget are omitted");
                }
            }));

            cases.Add(CaseAsync("separator_without_handoff_mission_line_keeps_trim", "A prior-stage heading without the handoff mission line keeps the existing trim", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.MaxMissionRecoveryAttempts = 2;
                    MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                    IncidentService incidents = new IncidentService(testDb.Driver);
                    Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);

                    string taskTail = "fake-handoff-tail";
                    string task = new string('f', 2500)
                        + "\n\n---\n## Prior Stage Output\nThis is ordinary task text.\n"
                        + new string('f', 1000)
                        + taskTail;
                    AssertTrue(task.Length > 3000, "the imitated heading sits in a long description");
                    AssertFalse(task.Substring(0, 3000).Contains(taskTail, StringComparison.Ordinal), "the tail sits past the budget");

                    string embedded = await RescueTaskTextAsync(testDb, coordinator, incidents, vessel.Id, task).ConfigureAwait(false);
                    AssertEqual(task.Substring(0, 3000) + "...(truncated)", embedded, "an imitated heading does not keep the rest of the task");
                    AssertFalse(embedded.Contains(taskTail, StringComparison.Ordinal), "the imitated suffix is not preserved");
                }
            }));

            foreach (string operation in new[] { "cancel_original", "delete_original", "cancel_rescue", "delete_rescue" })
            {
                cases.Add(CaseAsync("operator_" + operation + "_stops_recovery", "Operator " + operation + " stops further rescue dispatch", TestTags.Negative, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    ArmadaSettings settings = new ArmadaSettings { MaxMissionRecoveryAttempts = 3 };
                    MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, settings);
                    IncidentService incidents = new IncidentService(testDb.Driver);
                    Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                    Mission failed = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Crash, "Agent process exited with code 1").ConfigureAwait(false);
                    await coordinator.MaintainAsync().ConfigureAwait(false);
                    Incident incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                    string targetId = operation.EndsWith("original", StringComparison.Ordinal) ? failed.Id : incident.RescueMissionIds[0];
                    if (operation.StartsWith("delete", StringComparison.Ordinal))
                        await testDb.Driver.Missions.DeleteAsync(targetId).ConfigureAwait(false);
                    else
                    {
                        Mission target = (await testDb.Driver.Missions.ReadAsync(targetId).ConfigureAwait(false))!;
                        target.Status = MissionStatusEnum.Cancelled;
                        await testDb.Driver.Missions.UpdateAsync(target).ConfigureAwait(false);
                    }
                    await coordinator.MaintainAsync().ConfigureAwait(false);
                    await coordinator.MaintainAsync().ConfigureAwait(false);
                    incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                    AssertEqual(IncidentStatusEnum.Closed, incident.Status, "operator intent closes the recovery chain");
                    AssertEqual(1, incident.RecoveryAttempts, "no replacement rescue after cancellation or deletion");
                    AssertEqual(1, incident.RescueMissionIds.Count, "no additional rescue linked");
                    AssertContains("Recovery stopped", incident.RecoveryNotes ?? String.Empty, "closure must not claim a successful fix");
                }));
            }

            cases.Add(CaseAsync("rescue_keeps_strict_target_and_voyage_without_a_slot", "UT-03: a rescue keeps the original's strict target and voyage, waits for a matching captain, and holds no slot in the halted voyage", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                Vessel vessel = new Vessel("recovery-vessel", "https://github.com/test/repo.git") { DefaultBranch = "main", MaxParallelVoyages = 1 };
                vessel = await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
                Voyage voyage = await testDb.Driver.Voyages.CreateAsync(new Voyage("halted voyage") { Status = VoyageStatusEnum.Cancelled }).ConfigureAwait(false);
                Mission original = new Mission("J3 task 4", "Add file four.");
                original.VesselId = vessel.Id;
                original.VoyageId = voyage.Id;
                original.EmployeeName = LegacyPersonaDuties.Worker;
                original.Status = MissionStatusEnum.Failed;
                original.FailureKind = MissionFailureKindEnum.Crash;
                original.FailureReason = "Agent process exited with code 1 (provider error: Invalid API key)";
                original.CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, Strict = true };
                original.CaptainTargetSource = CaptainTargetSourceEnum.Mission;
                original = await testDb.Driver.Missions.CreateAsync(original).ConfigureAwait(false);

                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                await coordinator.MaintainAsync().ConfigureAwait(false);
                Mission rescue = (await testDb.Driver.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false)).Single(m => m.IsRescue);
                AssertEqual(voyage.Id, rescue.VoyageId, "the rescue keeps the original's voyage");
                AssertNotNull(rescue.CaptainTarget, "the rescue keeps the original's target");
                AssertEqual(CaptainTargetKindEnum.Runtime, rescue.CaptainTarget!.Kind, "target kind");
                AssertEqual(AgentRuntimeEnum.ClaudeCode, rescue.CaptainTarget.Runtime, "target runtime");
                AssertTrue(rescue.CaptainTarget.Strict, "the target stays strict");
                AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, rescue.CaptainTarget.Strategy, "target strategy");
                AssertEqual(CaptainTargetSourceEnum.Mission, rescue.CaptainTargetSource, "target source");

                // Only a captain of another runtime is free: the strict rescue waits for Claude Code instead of running there,
                // and the halted voyage does not cancel it.
                ArmadaSettings settings = new ArmadaSettings();
                settings.DocksDirectory = TestTemp.NewDirectory("rescue_docks");
                settings.ReposDirectory = TestTemp.NewDirectory("rescue_repos");
                settings.LogDirectory = TestTemp.NewDirectory("rescue_logs");
                LoggingModule logging = CreateLogging();
                StubGitService git = new StubGitService();
                IDockService docks = new DockService(logging, testDb.Driver, settings, git);
                CaptainService captains = new CaptainService(logging, testDb.Driver, settings, git, docks);
                MissionService missions = new MissionService(logging, testDb.Driver, settings, docks, captains, git: git);
                await CaptainAssignmentFixture.CreateAsync(testDb.Driver, new Captain("qwen-research") { Runtime = AgentRuntimeEnum.Codex }).ConfigureAwait(false);
                AssertFalse(await missions.TryAssignAsync(rescue, vessel).ConfigureAwait(false), "no captain outside the strict target takes the rescue");
                Mission waiting = (await testDb.Driver.Missions.ReadAsync(rescue.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, waiting.Status, "the rescue waits; the settled voyage does not cancel it");
                AssertNull(waiting.CaptainId, "no captain assigned");

                // The rescue needs no voyage slot to start, and holds none while it waits, runs or sits unlanded.
                Mission standalone = await testDb.Driver.Missions.CreateAsync(new Mission("other work", "x") { VesselId = vessel.Id, Status = MissionStatusEnum.InProgress }).ConfigureAwait(false);
                List<MissionAdmissionSnapshot> snapshots = await testDb.Driver.Missions.EnumerateAdmissionSnapshotsAsync(vessel.Id).ConfigureAwait(false);
                AssertNull(VesselAdmission.EvaluateSnapshots(waiting, vessel, snapshots), "the rescue is admitted while another voyage holds the only slot");
                standalone.Status = MissionStatusEnum.Complete;
                await testDb.Driver.Missions.UpdateAsync(standalone).ConfigureAwait(false);
                waiting.Status = MissionStatusEnum.WorkProduced;
                await testDb.Driver.Missions.UpdateAsync(waiting).ConfigureAwait(false);
                Mission next = await testDb.Driver.Missions.CreateAsync(new Mission("next work", "y") { VesselId = vessel.Id, Status = MissionStatusEnum.Pending }).ConfigureAwait(false);
                snapshots = await testDb.Driver.Missions.EnumerateAdmissionSnapshotsAsync(vessel.Id).ConfigureAwait(false);
                AssertNull(VesselAdmission.EvaluateSnapshots(next, vessel, snapshots), "an unlanded rescue does not hold the vessel's only voyage slot");
            }));

            cases.Add(CaseAsync("failure_without_a_vessel_does_not_stop_recovery", "A failed mission without a vessel is not rescued and does not keep another failed mission from its rescue", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
                Mission scratch = new Mission("No repository", "Write a note.") { WorkspaceKind = WorkspaceKindEnum.Scratch, Status = MissionStatusEnum.Failed, FailureKind = MissionFailureKindEnum.Crash, FailureReason = "Agent process exited with code 1" };
                scratch = await testDb.Driver.Missions.CreateAsync(scratch).ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Crash, "Agent process exited with code 1").ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                await coordinator.MaintainAsync().ConfigureAwait(false);
                AssertEqual(1, (await testDb.Driver.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false)).Count(m => m.IsRescue), "the mission with a repository is rescued");
                AssertFalse((await ReadRecoveryIncidentsAsync(new IncidentService(testDb.Driver)).ConfigureAwait(false)).Any(i => i.MissionId == scratch.Id), "a rescue lands code, so there is nothing to rescue without a repository");
            }));

            foreach (MissionStatusEnum settled in new[] { MissionStatusEnum.Complete, MissionStatusEnum.InProgress })
            {
                cases.Add(CaseAsync("original_" + settled.ToString().ToLowerInvariant() + "_gets_no_second_rescue", "A mission that was restarted and is " + settled + " gets no further rescue", TestTags.Negative, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(CreateLogging(), testDb.Driver, new ArmadaSettings { MaxMissionRecoveryAttempts = 3 });
                    IncidentService incidents = new IncidentService(testDb.Driver);
                    Vessel vessel = await CreateVesselAsync(testDb).ConfigureAwait(false);
                    Mission original = await CreateFailedMissionAsync(testDb, vessel.Id, MissionFailureKindEnum.Crash, "Agent process exited with code 1").ConfigureAwait(false);
                    await coordinator.MaintainAsync().ConfigureAwait(false);
                    Incident incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                    await FailMissionAsync(testDb, incident.RescueMissionIds[0], MissionFailureKindEnum.Crash, "Agent process exited with code 1").ConfigureAwait(false);
                    original = (await testDb.Driver.Missions.ReadAsync(original.Id).ConfigureAwait(false))!;
                    original.Status = settled;
                    original.FailureReason = null;
                    original.FailureKind = null;
                    await testDb.Driver.Missions.UpdateAsync(original).ConfigureAwait(false);

                    await coordinator.MaintainAsync().ConfigureAwait(false);
                    incident = (await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false))[0];
                    AssertEqual(1, incident.RescueMissionIds.Count, "the same work is not built a second time");
                    AssertEqual(settled == MissionStatusEnum.Complete ? IncidentStatusEnum.Closed : IncidentStatusEnum.Open, incident.Status);
                }));
            }

            return new TestSuiteDescriptor(
                suiteId: "Services.MissionRecoveryCoordinator",
                displayName: "Mission Recovery Coordinator",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static async Task<Vessel> CreateVesselAsync(TestDatabase testDb)
        {
            Vessel vessel = new Vessel("recovery-vessel", "https://github.com/test/repo.git");
            vessel.DefaultBranch = "main";
            return await testDb.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
        }

        private static async Task<Mission> CreateFailedMissionAsync(TestDatabase testDb, string vesselId, MissionFailureKindEnum? failureKind, string failureReason)
        {
            Mission mission = new Mission("Do the thing", "Implement the thing correctly.");
            mission.VesselId = vesselId;
            mission.Status = MissionStatusEnum.Failed;
            mission.FailureKind = failureKind;
            mission.FailureReason = failureReason;
            mission.DiffSnapshot = "diff --git a/x.cs b/x.cs\n+++ b/x.cs\n+broken";
            return await testDb.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);
        }

        private static async Task<string> RescueTaskTextAsync(
            TestDatabase testDb,
            MissionRecoveryCoordinator coordinator,
            IncidentService incidents,
            string vesselId,
            string description,
            bool withRecordedWork = false)
        {
            Mission failed = await CreateFailedMissionAsync(
                testDb,
                vesselId,
                withRecordedWork ? MissionFailureKindEnum.LandingConflict : MissionFailureKindEnum.Compile,
                "Definition-of-Done gate failed (Compile): build phase exited 1").ConfigureAwait(false);
            failed.Title = "Keep the prior stage";
            failed.Description = description;
            if (withRecordedWork)
            {
                // A recorded commit on a branch selects the integration brief instead of the re-implementation brief.
                failed.Status = MissionStatusEnum.LandingFailed;
                failed.CommitHash = "6add5c4f0a1b2c3d4e5f60718293a4b5c6d7e8f9";
                failed.BranchName = "armada/worker/" + failed.Id;
            }
            await testDb.Driver.Missions.UpdateAsync(failed).ConfigureAwait(false);

            await coordinator.MaintainAsync().ConfigureAwait(false);

            List<Incident> recovery = await ReadRecoveryIncidentsAsync(incidents).ConfigureAwait(false);
            Incident incident = recovery.Single(item => item.MissionId == failed.Id);
            Mission rescue = (await testDb.Driver.Missions.ReadAsync(incident.RescueMissionIds[0]).ConfigureAwait(false))!;
            string brief = rescue.Description ?? String.Empty;
            if (withRecordedWork)
                AssertContains("Do NOT re-implement", brief, "the recorded commit selects the integration brief");
            else
                AssertContains("Re-implement the change correctly", brief, "no recorded commit selects the re-implementation brief");
            AssertContains("+broken", brief, "the prior diff excerpt remains");
            AssertContains("Definition-of-Done gate failed (Compile)", brief, "the failure reason remains");
            return EmbeddedOriginalDescription(brief, failed.Title);
        }

        private static string EmbeddedOriginalDescription(string brief, string title)
        {
            string startToken = "## Original Mission\n" + title + "\n\n";
            int start = brief.IndexOf(startToken, StringComparison.Ordinal);
            AssertTrue(start >= 0, "the rescue brief contains the original mission heading");
            int textAt = start + startToken.Length;
            string endToken = "\n\n## Failure To Fix\n";
            int end = brief.IndexOf(endToken, textAt, StringComparison.Ordinal);
            AssertTrue(end >= textAt, "the rescue brief contains the failure section");
            return brief.Substring(textAt, end - textAt);
        }

        private static async Task FailMissionAsync(TestDatabase testDb, string missionId, MissionFailureKindEnum failureKind, string failureReason)
        {
            Mission mission = (await testDb.Driver.Missions.ReadAsync(missionId).ConfigureAwait(false))!;
            mission.Status = MissionStatusEnum.Failed;
            mission.FailureKind = failureKind;
            mission.FailureReason = failureReason;
            await testDb.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
        }

        private static async Task<List<Incident>> ReadRecoveryIncidentsAsync(IncidentService incidents)
        {
            AuthContext auth = AuthContext.Authenticated("system", "system", true, false, "UnitTest");
            EnumerationResult<Incident> result = await incidents.EnumerateAsync(auth, new IncidentQuery { MaxResults = 200 }).ConfigureAwait(false);
            return result.Objects.Where(i => !String.IsNullOrEmpty(i.FailureKind)).ToList();
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.MissionRecoveryCoordinator",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (System.Threading.CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
