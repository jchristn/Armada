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
                Case("every_transition", "Every waiting state is entered only from a running one and left only to Pending, Failed or Cancelled, checked on the stored mission", TestTags.Positive, EveryTransitionAsync),
                Case("park_and_resume", "Each waiting state ends the run, keeps the work, frees the captain, spends no recovery and starts again with a note", TestTags.Positive, ParkAsync),
                Case("recovery_rows", "A restart, a lost dock and a missing process leave a waiting mission as it is", TestTags.Positive, RecoveryAsync),
                Case("dock_kept_then_given_back", "The dock is kept for its set time, then given back, and the mission keeps waiting", TestTags.Positive, DockAsync),
                Case("dock_given_back_at_once", "With no time set the dock goes at once", TestTags.Positive, DockAtOnceAsync),
                Case("manager_told_once", "The manager is told once, after its set time, also after a restart", TestTags.Positive, ManagerAsync),
                Case("wait_of_a_cancelled_mission", "The wait of a mission that was cancelled is dropped", TestTags.Negative, CancelledAsync),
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
                    bool into = other == MissionStatusEnum.InProgress || other == MissionStatusEnum.Testing;
                    bool outOf = other == MissionStatusEnum.Pending || other == MissionStatusEnum.Failed || other == MissionStatusEnum.Cancelled;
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
