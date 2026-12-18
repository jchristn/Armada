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
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Restart safety of wakes (AG-5.14): the Admiral stops at each wake crash point, its lease runs out, and the next Admiral
    /// finishes the wake with one wake row, one turn, and the outcome applied to the order once.
    /// </summary>
    public sealed class WakeCrashPointsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.WakeCrashPoints";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("crash_after_claim", "Stopped after the claim: the next Admiral takes the wake over and files its one turn", TestTags.Positive, AfterClaimAsync),
                Case("crash_after_item_planned", "Stopped after the item id is written: the next Admiral files that same item once", TestTags.Positive, AfterItemPlannedAsync),
                Case("crash_after_turn_filed", "Stopped after the turn is filed: the next Admiral starts the wake without filing it again", TestTags.Positive, AfterTurnFiledAsync),
                Case("crash_after_outcome_stored", "Stopped after the outcome is stored: the next Admiral applies it to the order once", TestTags.Positive, AfterOutcomeStoredAsync),
                Case("crash_after_manual_claim", "Stopped after a manual wake's claim: the next Admiral starts it and the schedule does not move", TestTags.Positive, AfterManualClaimAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Wake crash points", cases);
        }

        private static async Task AfterClaimAsync(WakeRig rig)
        {
            StandingOrder order = await ArmAsync(rig);
            await CrashAsync(CrashPointNames.WakeClaimed, () => rig.Scheduler.TickAsync());
            Wake claimed = await rig.OpenWakeAsync(order);
            AssertEqual(WakeStateEnum.Claimed, claimed.State);
            AssertNull(claimed.InboxItemId, "nothing planned yet");
            await RestartAndCheckAsync(rig, order, claimed);
        }

        private static async Task AfterItemPlannedAsync(WakeRig rig)
        {
            StandingOrder order = await ArmAsync(rig);
            await CrashAsync(CrashPointNames.WakeItemPlanned, () => rig.Scheduler.TickAsync());
            Wake claimed = await rig.OpenWakeAsync(order);
            AssertNotNull(claimed.InboxItemId, "the item id is written first");
            AssertNull(await rig.Db.EmployeeInbox.ReadAsync(claimed.InboxItemId!), "but not filed");
            Wake running = await RestartAndCheckAsync(rig, order, claimed);
            AssertEqual(claimed.InboxItemId, running.InboxItemId, "the planned item");
        }

        private static async Task AfterTurnFiledAsync(WakeRig rig)
        {
            StandingOrder order = await ArmAsync(rig);
            await CrashAsync(CrashPointNames.WakeTurnFiled, () => rig.Scheduler.TickAsync());
            Wake claimed = await rig.OpenWakeAsync(order);
            AssertEqual(WakeStateEnum.Claimed, claimed.State);
            AssertNotNull(await rig.Db.EmployeeInbox.ReadAsync(claimed.InboxItemId!), "filed");
            AssertEqual(1, rig.Turns.Filed.Count);
            Wake running = await RestartAndCheckAsync(rig, order, claimed);
            AssertEqual(claimed.InboxItemId, running.InboxItemId);
        }

        private static async Task AfterOutcomeStoredAsync(WakeRig rig)
        {
            StandingOrder order = await ArmAsync(rig);
            await rig.Scheduler.TickAsync();
            Wake wake = await rig.OpenWakeAsync(order);
            Turn turn = await rig.TurnForAsync(wake);
            AuthContext run = rig.RunFor(turn, rig.Fx.Director);
            await CrashAsync(CrashPointNames.WakeOutcomeStored, () => rig.Outcomes.SubmitAsync(run, new WakeOutcomeRequest { WakeId = wake.Id, Outcome = WakeOutcomeEnum.Quiet, Summary = "green" }));
            Wake ended = (await rig.Db.Wakes.ReadAsync(wake.Id))!;
            AssertEqual(WakeStateEnum.Ended, ended.State, "the outcome is stored");
            StandingOrder unapplied = await rig.ReadAsync(order);
            AssertNull(unapplied.LastWakeId, "not applied to the order yet");
            AssertEqual(15, unapplied.CurrentIntervalMinutes);

            WakeScheduler next = await RestartAsync(rig);
            WakePass pass = await next.TickAsync();
            AssertTrue(pass.HoldsLease);
            AssertEqual(1, pass.Recovered, "applied on the lease take");
            StandingOrder applied = await rig.ReadAsync(order);
            AssertEqual(wake.Id, applied.LastWakeId);
            AssertEqual(30, applied.CurrentIntervalMinutes, "Quiet doubled once");

            // The turn ends after the restart: nothing more happens to the order.
            await rig.Db.EmployeeInbox.CompleteAsync(wake.InboxItemId!, InboxItemOutcomeEnum.Answered);
            await rig.Outcomes.OnTurnEndedAsync(turn, true);
            await next.TickAsync();
            AssertEqual(30, (await rig.ReadAsync(order)).CurrentIntervalMinutes, "still once");
            AssertEqual(0, await rig.Outcomes.ApplyMissedAsync(), "nothing left to apply");
        }

        private static async Task AfterManualClaimAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            rig.Scheduler.LeaseTtl = TimeSpan.FromMilliseconds(400);
            await rig.Scheduler.TickAsync();
            DateTime? due = (await rig.ReadAsync(order)).NextDueUtc;
            await CrashAsync(CrashPointNames.WakeClaimed, () => rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, "after the deploy"));
            Wake claimed = await rig.OpenWakeAsync(order);
            AssertEqual(WakeSourceEnum.Manual, claimed.Source);
            Wake running = await RestartAndCheckAsync(rig, order, claimed);
            AssertContains("after the deploy", rig.Turns.Filed.Single().Body);
            await rig.ReportAsync(running, rig.Fx.Director, WakeOutcomeEnum.Acted);
            AssertEqual(due, (await rig.ReadAsync(order)).NextDueUtc, "the schedule did not move");
        }

        // An order due now, with a first scheduler that holds a short lease, so its death lets the next one take over.
        private static async Task<StandingOrder> ArmAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            rig.Scheduler.LeaseTtl = TimeSpan.FromMilliseconds(400);
            AssertTrue((await rig.Scheduler.TickAsync()).HoldsLease);
            rig.Clock.Advance(TimeSpan.FromMinutes(16));
            return order;
        }

        private static async Task CrashAsync(string point, Func<Task> operation)
        {
            CrashRunOutcomeEnum outcome = await CrashRun.RunAsync(point, operation).ConfigureAwait(false);
            AssertEqual(CrashRunOutcomeEnum.Crashed, outcome, point);
        }

        private static async Task<WakeScheduler> RestartAsync(WakeRig rig)
        {
            await Task.Delay(600).ConfigureAwait(false);
            return rig.NewScheduler("admiral:restarted");
        }

        private static async Task<Wake> RestartAndCheckAsync(WakeRig rig, StandingOrder order, Wake claimed)
        {
            WakeScheduler next = await RestartAsync(rig).ConfigureAwait(false);
            WakePass pass = await next.TickAsync().ConfigureAwait(false);
            AssertTrue(pass.HoldsLease, "the next Admiral takes the lease");
            AssertEqual(1, pass.TakenOver);
            AssertEqual(1, pass.Started);
            Wake running = await rig.OpenWakeAsync(order).ConfigureAwait(false);
            AssertEqual(claimed.Id, running.Id, "the same wake");
            AssertEqual(WakeStateEnum.Running, running.State);
            AssertEqual(claimed.Attempt + 1, running.Attempt, "the next attempt");
            AssertEqual("admiral:restarted", running.ClaimedBy);
            AssertEqual(1, (await rig.WakesOfAsync(order).ConfigureAwait(false)).Count, "one wake row");
            AssertEqual(1, rig.Turns.Filed.Count, "one turn");
            List<EmployeeInboxItem> pending = await rig.Db.EmployeeInbox.EnumeratePendingAsync(rig.Turns.Filed[0].ConversationId!, 10).ConfigureAwait(false);
            AssertEqual(1, pending.Count(i => i.DedupeKey == "wake:" + claimed.Id), "one item in the queue");
            return running;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<WakeRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(new WakeRig(fx)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
