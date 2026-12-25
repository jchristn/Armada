namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Waiting states (AG-7.8): every way into and out of one, what a restart and a lost dock change, how long a dock is kept,
    /// and when the manager hears of it.
    /// </summary>
    public sealed class WaitingStatesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.WaitingStates";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Waiting states (AG-7.8)", new List<TestCaseDescriptor>
            {
                Case("every_transition", "Every waiting state is entered only from a running one (a review that waits on a dispute also from its finished work) and left only to Pending, Failed or Cancelled (that review also to its finished work), checked on the stored mission", TestTags.Positive, EveryTransitionAsync),
                Case("park_and_resume", "Each waiting state ends the run, keeps the work, frees the captain, spends no recovery and starts again with a note", TestTags.Positive, ParkAsync),
                Case("recovery_rows", "A restart, a lost dock and a missing process leave a waiting mission as it is", TestTags.Positive, RecoveryAsync),
                Case("dock_kept_then_given_back", "The dock is kept for its set time, then given back, and the mission keeps waiting", TestTags.Positive, DockAsync),
                Case("dock_given_back_at_once", "With no time set the dock goes at once", TestTags.Positive, DockAtOnceAsync),
                Case("manager_told_once", "The manager is told once, after its set time, also after a restart", TestTags.Positive, ManagerAsync),
                Case("manager_told_of_a_dispute", "The manager of a review that waits on a dispute is told once that it needs the decision of that dispute", TestTags.Positive, DisputeManagerAsync),
                Case("wait_of_a_cancelled_mission", "The wait of a mission that was cancelled is dropped", TestTags.Negative, CancelledAsync),
                Case("builder_waits_for_its_plan", "A builder that says its own slice is wrong waits for the plan, the planner may change that slice, and the answer starts the builder again, also after a restart", TestTags.Positive, AmendmentAsync),
                Case("other_slices_do_not_wait", "A builder that reports a slice it does not build on keeps running", TestTags.Negative, OtherSliceAsync),
                Case("only_what_waits", "Nothing is parked that does not run, and nothing starts that waits for something else", TestTags.Negative, OnlyAsync)
            });
        }

        private static async Task EveryTransitionAsync(EscalationRig rig)
        {
            AssertEqual(3, MissionStateMachine.WaitingStatuses.Count);
            foreach (MissionStatusEnum waiting in MissionStateMachine.WaitingStatuses)
            {
                foreach (MissionStatusEnum other in Enum.GetValues<MissionStatusEnum>().Where(s => s != waiting))
                {
                    // A finished review whose blocking finding is in dispute waits for the decision; upheld, it has done its job.
                    bool review = waiting == MissionStatusEnum.AwaitingAnswer && other == MissionStatusEnum.WorkProduced;
                    bool into = other == MissionStatusEnum.InProgress || other == MissionStatusEnum.Testing || review;
                    bool outOf = other == MissionStatusEnum.Pending || other == MissionStatusEnum.Failed || other == MissionStatusEnum.Cancelled || review;
                    AssertEqual(into, await MoveAsync(rig, other, waiting), other + " to " + waiting);
                    AssertEqual(outOf, await MoveAsync(rig, waiting, other), waiting + " to " + other);
                }
            }
        }

        // Stores a mission in one status and asks the checked transition for the other.
        private static async Task<bool> MoveAsync(EscalationRig rig, MissionStatusEnum from, MissionStatusEnum to)
        {
            Mission mission = await rig.Db.Missions.CreateAsync(new Mission("walk") { TenantId = EmployeeFixture.TenantA, Status = from });
            bool moved = await rig.Run.Admiral.Transitions.TryTransitionAsync(mission, new[] { from }, to, null);
            AssertEqual(moved ? to : from, (await rig.Db.Missions.ReadAsync(mission.Id))!.Status);
            return moved;
        }

        private static async Task ParkAsync(EscalationRig rig)
        {
            await rig.MissionAsync();
            string dockId = rig.Run.Mission.DockId!;
            foreach (MissionStatusEnum waiting in MissionStateMachine.WaitingStatuses)
            {
                Mission running = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
                running.Status = MissionStatusEnum.InProgress;
                running.CaptainId = rig.Run.Captain.Id;
                running.DockId = waiting == MissionStateMachine.WaitingStatuses[0] ? dockId : null;
                await rig.Db.Missions.UpdateAsync(running);
                AssertTrue(await rig.Run.Admiral.Waiting.ParkAsync(running.Id, waiting, "ref_one", "a test"), waiting + " parks");
                Mission parked = (await rig.Db.Missions.ReadAsync(running.Id))!;
                AssertEqual(waiting, parked.Status);
                AssertNull(parked.CaptainId, "no seat");
                AssertNull(parked.ProcessId);
                AssertNull(parked.CompletedUtc);
                AssertEqual(CaptainStateEnum.Idle, (await rig.Db.Captains.ReadAsync(rig.Run.Captain.Id))!.State);
                AssertEqual(waiting, (await rig.Db.MissionWaits.ReadAsync(running.Id))!.Status);
                AssertTrue(await rig.Run.Admiral.Waiting.ResumeAsync(running.Id, waiting, "Asked and answered " + waiting), waiting + " starts again");
                Mission again = (await rig.Db.Missions.ReadAsync(running.Id))!;
                AssertEqual(MissionStatusEnum.Pending, again.Status);
                AssertContains("answered " + waiting, MissionNotes.Get(again, MissionNoteKindEnum.Resume) ?? "");
                AssertNull(await rig.Db.MissionWaits.ReadAsync(running.Id));
                AssertEqual(0, again.ModelTimeoutRecoveries + again.ProcessExitRecoveries + again.AdmiralRestartRecoveries + again.HostLostRecoveries + again.StallRecoveryAttempts);
            }

            AssertFalse((await rig.Db.Docks.ReadAsync(dockId))!.Active, "a kept dock goes before the next run gets its own");
        }

        private static Task RecoveryAsync(EscalationRig rig)
        {
            foreach (MissionStatusEnum waiting in MissionStateMachine.WaitingStatuses)
            {
                foreach (string name in new[] { "waiting_restart", "waiting_dock_lost", "waiting_no_process" })
                {
                    RecoveryTableRow row = RecoveryDecisionTable.Rows.Single(r => r.Name == name);
                    AssertTrue(row.Statuses.Contains(waiting), name + " covers " + waiting);
                    AssertEqual(WorkRecoveryActionEnum.NoAction, row.Action);
                }
            }

            return Task.CompletedTask;
        }

        private static async Task DockAsync(EscalationRig rig)
        {
            await rig.MissionAsync();
            string id = rig.Run.Mission.Id;
            string dockId = rig.Run.Mission.DockId!;
            AssertTrue(await rig.Run.Admiral.Waiting.ParkAsync(id, MissionStatusEnum.AwaitingAmendment, "pln_one", "a plan"));
            AssertTrue((await rig.Db.Docks.ReadAsync(dockId))!.Active);
            rig.Now = rig.Now.AddMinutes(29);
            AssertEqual(0, await rig.Run.Admiral.Waiting.SweepAsync());
            AssertTrue((await rig.Db.Docks.ReadAsync(dockId))!.Active, "kept");
            rig.Now = rig.Now.AddMinutes(2);
            AssertEqual(1, await rig.Run.Admiral.Waiting.SweepAsync());
            AssertFalse((await rig.Db.Docks.ReadAsync(dockId))!.Active, "given back");
            AssertEqual(MissionStatusEnum.AwaitingAmendment, await rig.StatusAsync(), "still waiting");
            AssertNotNull((await rig.Db.MissionWaits.ReadAsync(id))!.DockReclaimedUtc);
            AssertEqual(0, await rig.Run.Admiral.Waiting.SweepAsync(), "once");
            AssertTrue(await rig.Run.Admiral.Waiting.ResumeAsync(id, MissionStatusEnum.AwaitingAmendment, "amended"));
        }

        private static async Task DockAtOnceAsync(EscalationRig rig)
        {
            await rig.MissionAsync();
            rig.Settings.Waiting.DockKeepMinutes = 0;
            AssertTrue(await rig.Run.Admiral.Waiting.ParkAsync(rig.Run.Mission.Id, MissionStatusEnum.AwaitingAnswer, "esc_one", "an answer"));
            AssertFalse((await rig.Db.Docks.ReadAsync(rig.Run.Mission.DockId!))!.Active);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, await rig.StatusAsync());
        }

        private static async Task ManagerAsync(EscalationRig rig)
        {
            await rig.MissionAsync();
            AssertTrue(await rig.Run.Admiral.Waiting.ParkAsync(rig.Run.Mission.Id, MissionStatusEnum.AwaitingAnswer, "esc_one", "an answer"));
            rig.Now = rig.Now.AddMinutes(31);
            await rig.Run.Admiral.Waiting.SweepAsync();
            AssertEqual(0, rig.Turns.Filed.Count, "not yet");
            rig.Now = rig.Now.AddMinutes(30);
            await rig.Run.Admiral.Waiting.SweepAsync();
            EmployeeInboxItem note = rig.Turns.Filed.Single();
            AssertEqual(rig.Fx.Director.Id, note.EmployeeId);
            AssertContains(rig.Run.Mission.Id, note.Body);
            AssertContains("esc_one", note.Body);
            MissionWaiting restarted = new MissionWaiting(rig.Run.Admiral) { UtcNow = () => rig.Now.AddDays(1), Turns = rig.Turns };
            AssertEqual(0, await restarted.SweepAsync());
            AssertEqual(1, rig.Turns.Filed.Count, "once");
        }

        private static async Task DisputeManagerAsync(EscalationRig rig)
        {
            await rig.MissionAsync();
            Mission review = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
            review.Status = MissionStatusEnum.WorkProduced;
            await rig.Db.Missions.UpdateAsync(review);
            AssertTrue(await rig.Run.Admiral.Transitions.TryTransitionAsync(review, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.AwaitingAnswer, null));
            await rig.Db.MissionWaits.SetAsync(new MissionWait { MissionId = review.Id, TenantId = review.TenantId, Status = MissionStatusEnum.AwaitingAnswer, ReferenceId = "fnd_one", SinceUtc = rig.Now, DockReclaimedUtc = rig.Now });
            rig.Now = rig.Now.AddMinutes(61);
            await rig.Run.Admiral.Waiting.SweepAsync();
            EmployeeInboxItem note = rig.Turns.Filed.Single();
            AssertContains("dispute over finding fnd_one", note.Body);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, await rig.StatusAsync(), "it still waits for the decision");
            await rig.Run.Admiral.Waiting.SweepAsync();
            AssertEqual(1, rig.Turns.Filed.Count, "once");
        }

        private static async Task CancelledAsync(EscalationRig rig)
        {
            await rig.MissionAsync();
            AssertTrue(await rig.Run.Admiral.Waiting.ParkAsync(rig.Run.Mission.Id, MissionStatusEnum.AwaitingAnswer, "esc_one", "an answer"));
            Mission mission = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
            AssertTrue(await rig.Run.Admiral.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.AwaitingAnswer }, MissionStatusEnum.Cancelled, null));
            rig.Now = rig.Now.AddMinutes(6);
            await rig.Run.Admiral.Waiting.SweepAsync();
            AssertNull(await rig.Db.MissionWaits.ReadAsync(mission.Id));
        }

        private static async Task AmendmentAsync(EscalationRig rig)
        {
            MissionService missions = Missions(rig);
            AuthContext builder = await SliceAsync(rig);
            Finding finding = await missions.Findings.FileAsync(builder, About(null));
            AssertTrue(await rig.UntilAsync(MissionStatusEnum.AwaitingAmendment), "the run ends");
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.Captains.ReadAsync(rig.Run.Captain.Id))!.State == CaptainStateEnum.Idle, 20000), "the captain is free");
            AssertEqual(finding.Id, (await rig.Db.MissionWaits.ReadAsync(rig.Run.Mission.Id))!.ReferenceId);
            AmendmentWaits restarted = new AmendmentWaits(rig.Db, rig.Run.Admiral.Waiting, rig.Logging);
            AssertEqual(0, await restarted.SweepAsync(), "nobody answered yet");

            Mission run = (await rig.Db.Missions.ReadAsync(finding.AmendmentMissionId!))!;
            AssertContains("can be changed", run.Description ?? "", "the planner knows that it may change the slice");
            MissionAssignmentBlocker? said = await missions.GetAssignmentBlockerAsync((await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!);
            AssertEqual(MissionAssignmentBlockerReasonEnum.AwaitingAmendment, said?.Reason, "every client reads why it waits");
            AssertEqual(run.EmployeeName, said!.SummaryParams!["holder"], "and who holds it");
            AssertEqual(run.Id, said.BlockingMissionIds.Single());
            AuthContext planner = rig.Fx.RunOf(rig.Fx.Director);
            planner.MissionId = run.Id;
            planner.LineageId = run.LineageId;
            await missions.PlanAmendments.AmendAsync(planner, new PlanAmendmentRequest { FindingId = finding.Id, Reason = "The file has another name.", Changes = new List<PlanSliceChange> { new PlanSliceChange { Slice = 1, Description = "Change src/Parser.cs." } } });
            AssertEqual(MissionStatusEnum.AwaitingAmendment, await rig.StatusAsync(), "the sweep starts it");
            AssertEqual(1, await restarted.SweepAsync());
            Mission again = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
            AssertEqual(MissionStatusEnum.Pending, again.Status);
            AssertContains("Change src/Parser.cs.", again.Description ?? "");
            AssertContains("The file has another name.", MissionNotes.Get(again, MissionNoteKindEnum.Resume) ?? "");
            AssertNull(await missions.PlanAmendments.FindHoldAsync(again, default), "and nothing holds it");
        }

        private static async Task OtherSliceAsync(EscalationRig rig)
        {
            AuthContext builder = await SliceAsync(rig);
            Mission mine = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
            await rig.Db.Missions.CreateAsync(new Mission("Slice 2") { TenantId = EmployeeFixture.TenantA, VoyageId = mine.VoyageId, VesselId = mine.VesselId, Duty = DutyEnum.Build, ArchitectSourceMissionId = mine.ArchitectSourceMissionId, ArchitectPlanIndex = 1 });
            MissionService missions = Missions(rig);
            missions.Findings.AuthorWaits = null;
            Finding finding = await missions.Findings.FileAsync(builder, About(2));
            AssertFalse(await new AmendmentWaits(rig.Db, rig.Run.Admiral.Waiting, rig.Logging).ParkAsync(finding));
            AssertEqual(MissionStatusEnum.InProgress, await rig.StatusAsync());
        }

        private static FindingFileRequest About(int? slice)
        {
            return new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Plan, Severity = HandoffFindingSeverityEnum.Blocking, Slice = slice, Scenario = "The slice names a file that does not exist." };
        }

        private static MissionService Missions(EscalationRig rig)
        {
            StubGitService git = new StubGitService();
            DockService docks = new DockService(rig.Logging, rig.Db, rig.Settings, git);
            MissionService missions = new MissionService(rig.Logging, rig.Db, rig.Settings, docks, new CaptainService(rig.Logging, rig.Db, rig.Settings, git, docks));
            missions.Findings.AuthorWaits = new AmendmentWaits(rig.Db, rig.Run.Admiral.Waiting, rig.Logging);
            return missions;
        }

        // The running mission of the rig becomes the build of slice 1 of a plan that Director made.
        private static async Task<AuthContext> SliceAsync(EscalationRig rig)
        {
            AuthContext run = await rig.MissionAsync();
            Mission mission = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
            if (mission.VoyageId == null) mission.VoyageId = (await rig.Db.Voyages.CreateAsync(new Voyage("plan") { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, Status = VoyageStatusEnum.InProgress })).Id;
            mission.LineageId = (await rig.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA })).Id;
            run.LineageId = mission.LineageId;
            Mission planner = await rig.Db.Missions.CreateAsync(new Mission("Plan it")
            {
                TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, VoyageId = mission.VoyageId, VesselId = mission.VesselId, LineageId = mission.LineageId, EmployeeId = rig.Fx.Director.Id, EmployeeName = rig.Fx.Director.Name,
                Duty = DutyEnum.Plan, Status = MissionStatusEnum.Complete, FanOutCompletedUtc = DateTime.UtcNow
            });
            mission.Duty = DutyEnum.Build;
            mission.EmployeeName = rig.Fx.Builder.Name;
            mission.ArchitectSourceMissionId = planner.Id;
            mission.ArchitectPlanIndex = 0;
            await rig.Db.Missions.UpdateAsync(mission);
            return run;
        }

        private static async Task OnlyAsync(EscalationRig rig)
        {
            await rig.MissionAsync();
            string id = rig.Run.Mission.Id;
            await AssertThrowsAsync<ArgumentException>(() => rig.Run.Admiral.Waiting.ParkAsync(id, MissionStatusEnum.Review, "x", "x"));
            AssertFalse(await rig.Run.Admiral.Waiting.ParkAsync("msn_none", MissionStatusEnum.AwaitingAnswer, "x", "x"));
            AssertTrue(await rig.Run.Admiral.Waiting.ParkAsync(id, MissionStatusEnum.AwaitingAnswer, "esc_one", "an answer"));
            AssertFalse(await rig.Run.Admiral.Waiting.ParkAsync(id, MissionStatusEnum.AwaitingAmendment, "x", "x"), "already waits");
            AssertFalse(await rig.Run.Admiral.Waiting.ResumeAsync(id, MissionStatusEnum.AwaitingAmendment, "n"), "waits for something else");
            AssertEqual(MissionStatusEnum.AwaitingAnswer, await rig.StatusAsync());
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EscalationRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EscalationRig rig = await EscalationRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
