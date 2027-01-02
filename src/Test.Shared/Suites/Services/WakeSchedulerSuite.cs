namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The wake scheduler (AG-5.6) and wake turns (AG-5.9) on a fake clock: the backoff table, jitter bounds, schedule bounds,
    /// a scheduled wake from claim to outcome, one outcome per wake, the pause after three failures, a held order, catch-up after
    /// a gap, a manual wake, the tenant's concurrency limit, the wake rate guard, a frozen employee, and a lease taken over
    /// in the middle of a wake. Nothing runs a harness: the tests play each turn through the inbox.
    /// </summary>
    public sealed class WakeSchedulerSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.WakeScheduler";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Plain("backoff_table", "Quiet and Failed double up to the maximum, Acted and Unreported leave the interval, Attention and Escalated hold at the maximum", TestTags.Positive, BackoffTable),
                Plain("jitter_bounds", "Jitter adds at most a tenth of the interval, and a cron order has none", TestTags.Positive, JitterBounds),
                Plain("schedule_bounds", "Intervals under 5 minutes or over 7 days, a cron that fires too often or never, and an unknown zone are refused with their codes", TestTags.Negative, ScheduleBounds),
                Case("scheduled_wake_runs_turn", "A due order is claimed once, files its turn with the wake prompt, and its Quiet outcome doubles the interval", TestTags.Positive, ScheduledWakeAsync),
                Case("one_outcome_per_wake", "A second outcome, or one from a turn that does not hold the wake, is refused with WakeOutcomeRefused", TestTags.Negative, OneOutcomeAsync),
                Case("three_failures_pause", "Unreported and Failed outcomes leave or back off the interval, and three in a row pause the order and tell its owner", TestTags.Negative, PauseAsync),
                Case("held_order", "Attention holds the order at its longest interval, the next wake updates the item in place, Quiet withdraws it, and an answer releases the hold", TestTags.Positive, HeldOrderAsync),
                Case("catch_up_after_gap", "After a gap, Skip records one Skipped wake and RunOnce runs one wake", TestTags.Positive, CatchUpAsync),
                Case("manual_wake", "A manual wake runs now, does not move the schedule, and a second one waits for the first", TestTags.Positive, ManualWakeAsync),
                Case("tenant_concurrency", "Wakes that come due together start up to the tenant's limit; the rest wait claimed", TestTags.Positive, ConcurrencyAsync),
                Case("waiting_for_a_captain_takes_no_place", "A wake whose turn waits for a captain does not count against the limit", TestTags.Positive, WaitingTurnAsync),
                Case("wake_starts_once", "Passes and manual wakes that run at the same time start a claimed wake once", TestTags.Reliability, StartsOnceAsync),
                Case("tenants_in_turn", "A tenant with many due orders does not keep another's from the page, and an order that is awake is left out", TestTags.Positive, TenantsInTurnAsync),
                Case("wake_attribution", "A wake says its employee's revision, the root of its tree and what fired it, and the login that ran it", TestTags.Positive, AttributionAsync),
                Case("interrupted_dispatch_and_missed_outcome", "A dispatch the Admiral stopped in ends Failed at the next one, and an ended wake its order never heard of is applied", TestTags.Reliability, InterruptedAsync),
                Case("wake_rate_guard", "A wake over the employee's hourly rate is Skipped and counted as a guard trip", TestTags.Negative, WakeRateAsync),
                Case("frozen_employee_skipped", "A wake of a frozen employee is Skipped, the order waits Frozen, and comes back when the freeze is released", TestTags.Negative, FrozenAsync),
                Case("lease_taken_over_mid_wake", "Only the lease holder runs passes; a takeover finishes a wake the first holder claimed, as its next attempt, and the first attempt can no longer write", TestTags.Positive, TakeoverAsync),
                Case("wake_retention", "Ended wakes older than the retention are deleted, the five latest of each order kept, and an open wake never", TestTags.Positive, RetentionAsync),
                Case("remote_employee_refused", "An order on a remote employee is refused with RemoteNotWakeable, and a wake of one that slipped through is Skipped", TestTags.Negative, RemoteAsync),
                Case("revisions_and_requester", "Every change is a revision with its origin; an employee sets its own and its team's orders, and an order it made for itself acts for its executive's owner", TestTags.Positive, RevisionsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Wake scheduler", cases);
        }

        private static void BackoffTable()
        {
            AssertEqual(30, WakeBackoff.Next(WakeOutcomeEnum.Quiet, 15, 15, 1440), "Quiet doubles");
            AssertEqual(1440, WakeBackoff.Next(WakeOutcomeEnum.Quiet, 1000, 15, 1440), "up to the maximum");
            AssertEqual(30, WakeBackoff.Next(WakeOutcomeEnum.Failed, 15, 15, 1440), "Failed backs off");
            AssertEqual(60, WakeBackoff.Next(WakeOutcomeEnum.Acted, 60, 15, 1440), "Acted leaves it");
            AssertEqual(60, WakeBackoff.Next(WakeOutcomeEnum.Unreported, 60, 15, 1440), "Unreported leaves it");
            AssertEqual(60, WakeBackoff.Next(WakeOutcomeEnum.Skipped, 60, 15, 1440), "Skipped leaves it");
            AssertEqual(1440, WakeBackoff.Next(WakeOutcomeEnum.Attention, 15, 15, 1440), "Attention holds at the maximum");
            AssertEqual(1440, WakeBackoff.Next(WakeOutcomeEnum.Escalated, 15, 15, 1440), "Escalated holds at the maximum");
            AssertEqual(15, WakeBackoff.Next(WakeOutcomeEnum.Acted, 5, 15, 1440), "never below the minimum");
            AssertTrue(WakeBackoff.CountsAsFailure(WakeOutcomeEnum.Failed) && WakeBackoff.CountsAsFailure(WakeOutcomeEnum.Unreported), "both count");
            AssertFalse(WakeBackoff.CountsAsFailure(WakeOutcomeEnum.Skipped), "a skip is no failure");
            AssertEqual(3, WakeBackoff.PauseAfter);
            AssertEqual(10.0, WakeBackoff.OnceDelay(10, 2, 10), "one-time wakes keep their time at first");
            AssertEqual(20.0, WakeBackoff.OnceDelay(10, 3, 10), "after three Quiet ones the last delay doubles");
            AssertEqual(240.0, WakeBackoff.OnceDelay(10, 7, 160), "up to four hours");
            AssertEqual(500.0, WakeBackoff.OnceDelay(500, 7, 160), "a longer delay is kept");
        }

        private static void JitterBounds()
        {
            ArmadaSettings settings = new ArmadaSettings();
            DateTime from = new DateTime(2026, 10, 7, 12, 0, 0, DateTimeKind.Utc);
            StandingOrder order = new StandingOrder { CurrentIntervalMinutes = 60 };
            AssertEqual(from.AddMinutes(60), StandingOrderSchedule.NextAfter(order, settings.Wakes, from, 0), "no jitter at zero");
            for (int i = 0; i < 200; i++)
            {
                double sample = i / 200.0;
                DateTime next = StandingOrderSchedule.NextAfter(order, settings.Wakes, from, sample)!.Value;
                AssertTrue(next >= from.AddMinutes(60) && next <= from.AddMinutes(66), "jitter within a tenth: " + next.ToString("o"));
            }

            AssertEqual(TimeSpan.FromSeconds(359), WakeBackoff.Jitter(60, 0.9999), "just under a tenth");
            StandingOrder cron = new StandingOrder { Definition = new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "0 7 * * *" } };
            AssertEqual(new DateTime(2026, 10, 8, 7, 0, 0, DateTimeKind.Utc), StandingOrderSchedule.NextAfter(cron, settings.Wakes, from, 0.9), "cron has no jitter");
            cron.Definition.TimeZone = "America/Los_Angeles";
            AssertEqual(new DateTime(2026, 10, 7, 14, 0, 0, DateTimeKind.Utc), StandingOrderSchedule.NextAfter(cron, settings.Wakes, from, 0), "seven in the morning in Los Angeles");
        }

        private static void ScheduleBounds()
        {
            DateTime now = new DateTime(2026, 10, 7, 12, 0, 0, DateTimeKind.Utc);
            AssertEqual(StandingOrderRefusedException.ScheduleOutOfBounds, Refusal(new StandingOrderDefinition { MinIntervalMinutes = 4 }, now), "under the floor");
            AssertEqual(StandingOrderRefusedException.ScheduleOutOfBounds, Refusal(new StandingOrderDefinition { MaxIntervalMinutes = 10081 }, now), "over the ceiling");
            AssertEqual(StandingOrderRefusedException.ScheduleOutOfBounds, Refusal(new StandingOrderDefinition { MinIntervalMinutes = 60, MaxIntervalMinutes = 30 }, now), "min over max");
            AssertEqual(StandingOrderRefusedException.ScheduleOutOfBounds, Refusal(new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "*/2 * * * *" }, now), "too often");
            AssertEqual(StandingOrderRefusedException.CronNeverFires, Refusal(new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "0 0 30 2 *" }, now), "the 30th of February");
            AssertThrows<ArgumentException>(() => StandingOrderSchedule.Check(new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "not cron" }, now), "does not parse");
            AssertThrows<ArgumentException>(() => StandingOrderSchedule.Check(new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "0 7 * * *", TimeZone = "Mars/Olympus" }, now), "unknown zone");
            StandingOrderSchedule.Check(new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "*/5 * * * *" }, now);
            StandingOrderSchedule.Check(new StandingOrderDefinition { MinIntervalMinutes = 5, MaxIntervalMinutes = 10080 }, now);
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find(StandingOrderRefusedException.ScheduleOutOfBounds), "registered");
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find(StandingOrderRefusedException.CronNeverFires), "registered");
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find(StandingOrderRefusedException.WakeOutcomeRefused), "registered");
        }

        // The prompt leaves the rules of reporting to the tool it names, so the tool has to say every one of them.
        private static void AssertToolExplainsOutcomes(WakeRig rig)
        {
            string tool = "";
            Armada.Server.Mcp.Tools.McpStandingOrderTools.Register((name, description, schema, handler) => { if (name == "armada_submit_wake_outcome") tool = description + System.Text.Json.JsonSerializer.Serialize(schema); }, rig.Orders, rig.Outcomes);
            foreach (string rule in new[]
            {
                "Quiet: all is healthy and you did nothing, so the next wake comes later", "Acted: you found something and dealt with it", "Attention: a person needs to look",
                "Escalated: you raised it with your manager", "Failed: you could not check", "What is wrong, for Attention or Escalated",
                "nextWakeMinutes asks for the next wake within the order's interval; after Quiet or Failed only for a sooner one"
            }) AssertContains(rule, tool.Replace("\\u0027", "'", StringComparison.Ordinal));
            foreach (IReadOnlyList<string> offer in new[] { ToolOffers.Executive, ToolOffers.Manager }) AssertTrue(offer.Contains("armada_submit_wake_outcome"), "every wake is sent the tool");
        }

        private static async Task ScheduledWakeAsync(WakeRig rig)
        {
            rig.Desk.Digest = "Build 41 of main failed.";
            List<WakeChange> changes = new List<WakeChange>();
            rig.Outcomes.OnChanged = changes.Add;
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            AssertStartsWith("sor_", order.Id);
            AssertEqual(StandingOrderStateEnum.Active, order.State);
            AssertEqual(rig.Now.AddMinutes(15), order.NextDueUtc, "the minimum interval, no jitter");
            AssertEqual(rig.Fx.Admin.UserId, order.RequestedByUserId);
            AssertEqual(StandingOrderOriginEnum.Person, order.Origin);

            Trigger Issues(string name, TriggerTargetKindEnum target, bool enabled) => new Trigger { TenantId = order.TenantId!, Name = name, Kind = TriggerKindEnum.GitHub, TargetKind = target, EmployeeId = order.EmployeeId, EventTypes = new List<string> { "issues" }, Filter = "acme/" + name, Enabled = enabled, CreatedByUserId = rig.Fx.Admin.UserId };
            await rig.Db.Triggers.CreateAsync(Issues("shop", TriggerTargetKindEnum.IntakeRule, true));
            await rig.Db.Triggers.CreateAsync(Issues("off", TriggerTargetKindEnum.IntakeRule, false));
            await rig.Db.Triggers.CreateAsync(Issues("pipes", TriggerTargetKindEnum.Pipeline, true));

            WakePass early = await rig.Scheduler.TickAsync();
            AssertTrue(early.HoldsLease, "the first scheduler takes the lease");
            AssertEqual(0, early.Claimed, "not due yet");

            WakePass pass = await rig.DueAsync(order);
            AssertEqual(1, pass.Claimed);
            AssertEqual(1, pass.Started);
            Wake wake = await rig.OpenWakeAsync(order);
            AssertStartsWith("wak_", wake.Id);
            AssertEqual(WakeStateEnum.Running, wake.State);
            AssertEqual(WakeSourceEnum.Schedule, wake.Source);
            AssertEqual(15, wake.IntervalMinutes);
            AssertNotNull(wake.LineageId, "a wake opens a lineage");
            Lineage lineage = (await rig.Db.Lineages.ReadAsync(wake.LineageId!))!;
            AssertEqual(LineageRootKindEnum.Schedule, lineage.RootKind);
            AssertEqual(order.Id, lineage.RootReference);
            AssertEqual(rig.Fx.Vp.Id, lineage.RootEmployeeId, "the root executive");
            AssertTrue(lineage.People.Any(p => p.UserId == rig.Fx.Admin.UserId), "the requester is the person behind it");

            EmployeeInboxItem note = rig.Turns.Filed.Single();
            AssertEqual(wake.InboxItemId, note.Id);
            AssertEqual("wake:" + wake.Id, note.DedupeKey);
            AssertEqual(rig.Fx.Director.Id, note.EmployeeId);
            AssertEqual(wake.LineageId, note.LineageId);
            AssertEqual(rig.Fx.Admin.UserId, note.SenderUserId);
            AssertContains("Keep the main branch green", note.Body);
            AssertContains("The last build passed", note.Body);
            AssertContains("Build 41 of main failed.", note.Body);
            AssertContains("- GitHub (issues) of acme/shop, through the trigger shop, kept as backlog objectives", note.Body, "a quiet day is a check without access to the source");
            AssertFalse(note.Body!.Contains("acme/off") || note.Body.Contains("acme/pipes"), "only what is on and wakes the employee");
            AssertContains("armada_submit_wake_outcome", note.Body);
            AssertContains(wake.Id, note.Body);
            AssertContains("Act only within what you may do, and escalate the rest", note.Body);
            AssertToolExplainsOutcomes(rig);

            WakePass again = await rig.Scheduler.TickAsync();
            AssertEqual(0, again.Claimed, "one wake at a time per order");
            AssertEqual(1, rig.Turns.Filed.Count);

            Wake ended = await rig.ReportAsync(wake, rig.Fx.Director, WakeOutcomeEnum.Quiet);
            AssertEqual(WakeStateEnum.Ended, ended.State);
            AssertEqual(WakeOutcomeEnum.Quiet, ended.Outcome);
            StandingOrder after = await rig.ReadAsync(order);
            AssertEqual(30, after.CurrentIntervalMinutes, "Quiet doubles");
            AssertEqual(rig.Now.AddMinutes(30), after.NextDueUtc);
            AssertEqual(WakeOutcomeEnum.Quiet, after.LastOutcome);
            AssertEqual(wake.Id, after.LastWakeId);
            AssertNotNull(after.LastWakeUtc);

            // The next wake reads the last one's summary.
            await rig.DueAsync(order);
            AssertContains("Looked at Quiet", rig.Turns.Filed.Last().Body);
            Wake second = await rig.OpenWakeAsync(order);
            Wake acted = await rig.ReportAsync(second, rig.Fx.Director, WakeOutcomeEnum.Acted, null, 600);
            after = await rig.ReadAsync(order);
            AssertEqual(30, after.CurrentIntervalMinutes, "Acted leaves it");
            AssertEqual(rig.Now.AddMinutes(600), after.NextDueUtc, "the time the turn asked for, inside the bounds");
            AssertEqual(WakeOutcomeEnum.Acted, acted.Outcome);

            // A quiet wake cannot jump over the backoff; it may come back sooner.
            await rig.DueAsync(order);
            await rig.ReportAsync(await rig.OpenWakeAsync(order), rig.Fx.Director, WakeOutcomeEnum.Quiet, null, 600);
            after = await rig.ReadAsync(order);
            AssertEqual(60, after.CurrentIntervalMinutes);
            AssertEqual(rig.Now.AddMinutes(60), after.NextDueUtc, "600 minutes asked, the backoff is at 60");
            await rig.DueAsync(order);
            await rig.ReportAsync(await rig.OpenWakeAsync(order), rig.Fx.Director, WakeOutcomeEnum.Quiet, null, 20);
            AssertEqual(rig.Now.AddMinutes(20), (await rig.ReadAsync(order)).NextDueUtc, "sooner is its choice");
            AssertTrue(changes.Any(c => c.WakeId == wake.Id && c.State == WakeStateEnum.Ended), "wake.changed for the end");
        }

        private static async Task OneOutcomeAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.DueAsync(order);
            Wake wake = await rig.OpenWakeAsync(order);
            Turn turn = await rig.TurnForAsync(wake);
            AuthContext run = rig.RunFor(turn, rig.Fx.Director);
            await AssertThrowsAsync<ArgumentException>(() => rig.Outcomes.SubmitAsync(run, new WakeOutcomeRequest { Outcome = WakeOutcomeEnum.Attention, Summary = "s" }), "Attention needs a condition");
            await AssertThrowsAsync<ArgumentException>(() => rig.Outcomes.SubmitAsync(run, new WakeOutcomeRequest { Outcome = WakeOutcomeEnum.Unreported, Summary = "s" }), "the server's outcome");
            AuthContext other = rig.Fx.RunOf(rig.Fx.Director);
            other.TurnId = "trn_other";
            StandingOrderRefusedException foreign = await CatchAsync<StandingOrderRefusedException>(() => rig.Outcomes.SubmitAsync(other, new WakeOutcomeRequest { WakeId = wake.Id, Outcome = WakeOutcomeEnum.Quiet, Summary = "s" }), "another run");
            AssertEqual(StandingOrderRefusedException.WakeOutcomeRefused, foreign.Code);

            Wake ended = await rig.Outcomes.SubmitAsync(run, new WakeOutcomeRequest { Outcome = WakeOutcomeEnum.Quiet, Summary = "All green" });
            AssertEqual(wake.Id, ended.Id, "the turn's one wake, without naming it");
            AssertEqual(turn.Id, ended.TurnId);
            StandingOrderRefusedException second = await CatchAsync<StandingOrderRefusedException>(() => rig.Outcomes.SubmitAsync(run, new WakeOutcomeRequest { WakeId = wake.Id, Outcome = WakeOutcomeEnum.Acted, Summary = "again" }), "second outcome");
            AssertEqual(StandingOrderRefusedException.WakeOutcomeRefused, second.Code);
            AssertTrue(second.IsConflict);
            AssertEqual(WakeOutcomeEnum.Quiet, (await rig.Db.Wakes.ReadAsync(wake.Id))!.Outcome, "the first one stands");
            await rig.Db.EmployeeInbox.CompleteAsync(wake.InboxItemId!, InboxItemOutcomeEnum.Answered);
            AssertEqual(0, await rig.Outcomes.OnTurnEndedAsync(turn, true), "nothing left to settle");
            AssertEqual(30, (await rig.ReadAsync(order)).CurrentIntervalMinutes, "applied once");
        }

        private static async Task PauseAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.DueAsync(order);
            await rig.EndSilentlyAsync(await rig.OpenWakeAsync(order), true);
            StandingOrder after = await rig.ReadAsync(order);
            AssertEqual(WakeOutcomeEnum.Unreported, after.LastOutcome);
            AssertEqual(15, after.CurrentIntervalMinutes, "Unreported leaves the interval");
            AssertEqual(1, after.ConsecutiveFailures);

            await rig.DueAsync(order);
            await rig.EndSilentlyAsync(await rig.OpenWakeAsync(order), false);
            after = await rig.ReadAsync(order);
            AssertEqual(WakeOutcomeEnum.Failed, after.LastOutcome, "a turn that failed");
            AssertEqual(30, after.CurrentIntervalMinutes, "Failed backs off");
            AssertEqual(StandingOrderStateEnum.Active, after.State);

            await rig.DueAsync(order);
            await rig.EndSilentlyAsync(await rig.OpenWakeAsync(order), true);
            after = await rig.ReadAsync(order);
            AssertEqual(StandingOrderStateEnum.Paused, after.State, "three in a row");
            AssertNull(after.NextDueUtc);
            AssertContains("3 wakes in a row", after.PausedReason ?? "");
            AssertEqual(1, rig.Desk.Told.Count, "the owner is told once");
            List<StandingOrderRevision> revisions = (await rig.Db.StandingOrders.EnumerateRevisionsAsync(order.Id, new EnumerationQuery { MaxResults = 10, Order = EnumerationOrderEnum.CreatedAscending })).Objects;
            AssertEqual("Paused", revisions.Last().Change);
            AssertEqual(StandingOrderOriginEnum.Admiral, revisions.Last().Origin);

            StandingOrder resumed = await rig.Orders.ResumeAsync(rig.Fx.Admin, order.Id, "fixed the captain");
            AssertEqual(StandingOrderStateEnum.Active, resumed.State);
            AssertEqual(0, resumed.ConsecutiveFailures);
            AssertEqual(15, resumed.CurrentIntervalMinutes, "back to the minimum");
        }

        private static async Task HeldOrderAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director, r => r.MaxIntervalMinutes = 240);
            await rig.DueAsync(order);
            await rig.ReportAsync(await rig.OpenWakeAsync(order), rig.Fx.Director, WakeOutcomeEnum.Attention, "main is red since build 41");
            StandingOrder held = await rig.ReadAsync(order);
            AssertTrue(held.IsHeld, "held");
            AssertEqual("main is red since build 41", held.HeldCondition);
            AssertEqual(1, rig.Desk.Raised.Count, "one item, one push");
            AssertEqual(rig.Now.AddMinutes(240), held.NextDueUtc, "looks again at the longest interval");

            await rig.DueAsync(order);
            AssertContains("main is red since build 41", rig.Turns.Filed.Last().Body, "the turn sees what it raised");
            await rig.ReportAsync(await rig.OpenWakeAsync(order), rig.Fx.Director, WakeOutcomeEnum.Attention, "main is still red");
            AssertEqual(1, rig.Desk.Raised.Count, "no new item");
            AssertEqual(1, rig.Desk.Updated.Count, "updated in place");
            held = await rig.ReadAsync(order);
            AssertEqual("main is still red", held.HeldCondition);

            await rig.DueAsync(order);
            await rig.ReportAsync(await rig.OpenWakeAsync(order), rig.Fx.Director, WakeOutcomeEnum.Quiet);
            StandingOrder cleared = await rig.ReadAsync(order);
            AssertFalse(cleared.IsHeld, "the condition cleared");
            AssertEqual(1, rig.Desk.Withdrawn.Count, "the item is withdrawn");

            // A hold a person answers releases the order to its schedule.
            await rig.DueAsync(order);
            await rig.ReportAsync(await rig.OpenWakeAsync(order), rig.Fx.Director, WakeOutcomeEnum.Escalated, "needs a decision on the flaky suite");
            held = await rig.ReadAsync(order);
            AssertTrue(held.IsHeld);
            rig.Desk.Answered.Add(held.HeldItemId!);
            WakePass pass = await rig.Scheduler.TickAsync();
            AssertEqual(1, pass.Released);
            StandingOrder released = await rig.ReadAsync(order);
            AssertFalse(released.IsHeld);
            AssertEqual(rig.Now.AddMinutes(released.CurrentIntervalMinutes), released.NextDueUtc);
        }

        private static async Task CatchUpAsync(WakeRig rig)
        {
            StandingOrder skip = await rig.CreateAsync(rig.Fx.Director);
            StandingOrder once = await rig.CreateAsync(rig.Fx.Builder, r => r.CatchUp = WakeCatchUpEnum.RunOnce);
            await rig.Scheduler.TickAsync();
            rig.Clock.Advance(TimeSpan.FromHours(6));
            WakePass pass = await rig.Scheduler.TickAsync();
            AssertEqual(1, pass.Skipped, "Skip records one Skipped wake");
            AssertEqual(1, pass.Started, "RunOnce runs one wake");
            List<Wake> skipped = await rig.WakesOfAsync(skip);
            AssertEqual(1, skipped.Count);
            AssertEqual(WakeOutcomeEnum.Skipped, skipped[0].Outcome);
            StandingOrder afterSkip = await rig.ReadAsync(skip);
            AssertTrue(afterSkip.NextDueUtc > rig.Now, "the next one is in the future");
            AssertEqual(0, afterSkip.ConsecutiveFailures, "a skip is no failure");
            List<Wake> ran = await rig.WakesOfAsync(once);
            AssertEqual(1, ran.Count, "once, not once per missed interval");
            AssertEqual(WakeStateEnum.Running, ran[0].State);
            AssertEqual(1, rig.Turns.Filed.Count);
        }

        private static async Task InterruptedAsync(WakeRig rig)
        {
            StandingOrder dispatching = await rig.CreateAsync(rig.Fx.Director);
            await rig.DueAsync(dispatching);
            Wake cut = await rig.OpenWakeAsync(dispatching);
            cut.InboxItemId = null;
            cut.ClaimedBy = "admiral:gone";
            AssertTrue(await rig.Db.Wakes.TryUpdateAsync(cut, WakeStateEnum.Running, cut.Attempt), "a dispatch another process ran");
            await rig.Scheduler.TickAsync();
            AssertEqual(WakeOutcomeEnum.Failed, (await rig.Db.Wakes.ReadAsync(cut.Id))!.Outcome);
            AssertEqual(cut.Id, (await rig.ReadAsync(dispatching)).LastWakeId, "and its order goes on");

            StandingOrder unheard = await rig.CreateAsync(rig.Fx.Builder);
            await rig.DueAsync(unheard);
            Wake ended = await rig.OpenWakeAsync(unheard);
            ended.State = WakeStateEnum.Ended;
            ended.Outcome = WakeOutcomeEnum.Quiet;
            ended.EndedUtc = rig.Now;
            AssertTrue(await rig.Db.Wakes.TryUpdateAsync(ended, WakeStateEnum.Running, ended.Attempt), "stored, and not applied to the order");
            await rig.Scheduler.TickAsync();
            AssertEqual(ended.Id, (await rig.ReadAsync(unheard)).LastWakeId, "the pass that found the instant used applied it");
        }

        private static async Task ManualWakeAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.Scheduler.TickAsync();
            DateTime? due = order.NextDueUtc;
            Wake wake = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, "the deploy just finished");
            AssertEqual(WakeSourceEnum.Manual, wake.Source);
            AssertEqual(WakeStateEnum.Running, wake.State, "the lease holder starts it at once");
            AssertEqual(rig.Fx.Admin.UserId, wake.SourceReference);
            AssertContains("the deploy just finished", rig.Turns.Filed.Single().Body);
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null), "a wake of it runs");
            await rig.ReportAsync(wake, rig.Fx.Director, WakeOutcomeEnum.Quiet);
            StandingOrder after = await rig.ReadAsync(order);
            AssertEqual(due, after.NextDueUtc, "the schedule did not move");
            AssertEqual(15, after.CurrentIntervalMinutes, "nor the interval");
            await rig.Orders.PauseAsync(rig.Fx.Admin, order.Id, null);
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null), "paused");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Orders.WakeAsync(rig.Fx.Admin, "sor_missing", null), "missing");
        }

        private static async Task ConcurrencyAsync(WakeRig rig)
        {
            rig.Settings.Wakes.MaxConcurrent = 1;
            StandingOrder first = await rig.CreateAsync(rig.Fx.Director);
            StandingOrder second = await rig.CreateAsync(rig.Fx.Builder);
            WakePass pass = await rig.DueAsync(first);
            AssertEqual(2, pass.Claimed);
            AssertEqual(1, pass.Started);
            AssertEqual(1, pass.Waiting);
            List<Wake> open = await rig.Db.Wakes.EnumerateOpenAsync(10);
            AssertEqual(1, open.Count(w => w.State == WakeStateEnum.Running));
            Wake running = open.Single(w => w.State == WakeStateEnum.Running);
            Wake waiting = open.Single(w => w.State == WakeStateEnum.Claimed);
            Employee runningEmployee = running.EmployeeId == rig.Fx.Director.Id ? rig.Fx.Director : rig.Fx.Builder;
            await rig.ReportAsync(running, runningEmployee, WakeOutcomeEnum.Quiet);
            WakePass next = await rig.Scheduler.TickAsync();
            AssertEqual(1, next.Started, "the waiting wake starts when one ends");
            AssertEqual(WakeStateEnum.Running, (await rig.Db.Wakes.ReadAsync(waiting.Id))!.State);
            AssertEqual(2, rig.Turns.Filed.Count);
            AssertTrue(first.Id != second.Id);
        }

        private static async Task WaitingTurnAsync(WakeRig rig)
        {
            rig.Settings.Wakes.MaxConcurrent = 1;
            StandingOrder first = await rig.CreateAsync(rig.Fx.Director);
            await rig.CreateAsync(rig.Fx.Builder);
            AssertEqual(1, (await rig.DueAsync(first)).Started);
            Wake running = (await rig.Db.Wakes.EnumerateOpenAsync(10)).Single(w => w.State == WakeStateEnum.Running);
            Turn turn = await rig.Db.Turns.CreateAsync(new Turn { TenantId = running.TenantId, EmployeeId = running.EmployeeId, UserId = rig.Fx.Admin.UserId! });
            AssertTrue(await rig.Db.EmployeeInbox.TryBindAsync(running.InboxItemId!, turn.Id), "bind");
            AssertEqual(0, (await rig.Scheduler.TickAsync()).Started, "a turn that was just queued still counts");
            await rig.Db.Turns.SetWaitAsync(turn.Id, MissionAssignmentBlockerReasonEnum.NoIdleCaptain, "busy");
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started, "the other wake takes the place");
        }

        private static async Task StartsOnceAsync(WakeRig rig)
        {
            rig.Settings.Wakes.MaxConcurrent = 1;
            StandingOrder first = await rig.CreateAsync(rig.Fx.Director);
            await rig.CreateAsync(rig.Fx.Builder);
            await rig.DueAsync(first);
            AssertEqual(1, rig.Turns.Filed.Count, "the second wake is claimed and waits");
            rig.Settings.Wakes.MaxConcurrent = 10;
            WakePass[] passes = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() => rig.Scheduler.TickAsync())));
            AssertEqual(1, passes.Sum(p => p.Started), "started once");
            AssertEqual(2, rig.Turns.Filed.Count, "and filed once");
        }

        private static async Task TenantsInTurnAsync(WakeRig rig)
        {
            Employee other = await rig.Fx.Employees.HireAsync(rig.Fx.Employees.AdminB, "Their executive");
            List<StandingOrder> busy = new List<StandingOrder>();
            for (int i = 0; i < 5; i++) busy.Add(await DueOrderAsync(rig, rig.Fx.Director, rig.Now.AddHours(-10 + i)));
            StandingOrder quiet = await DueOrderAsync(rig, other, rig.Now.AddMinutes(-1));
            List<StandingOrder> page = await rig.Db.StandingOrders.EnumerateDueAsync(rig.Now, 2);
            AssertEqual(busy[0].Id, page[0].Id, "the longest overdue first");
            AssertEqual(quiet.Id, page[1].Id, "then the other tenant's, before the second of the first");
            AssertTrue(await rig.Db.Wakes.TryClaimAsync(new Wake { TenantId = busy[0].TenantId, StandingOrderId = busy[0].Id, EmployeeId = busy[0].EmployeeId, DueUtc = rig.Now }), "claimed");
            AssertFalse((await rig.Db.StandingOrders.EnumerateDueAsync(rig.Now, 10)).Exists(o => o.Id == busy[0].Id), "an order that is awake has nothing to claim");
        }

        private static Task<StandingOrder> DueOrderAsync(WakeRig rig, Employee employee, DateTime dueUtc)
        {
            StandingOrder order = new StandingOrder
            {
                TenantId = employee.TenantId!, EmployeeId = employee.Id, State = StandingOrderStateEnum.Active, NextDueUtc = dueUtc, Definition = new StandingOrderDefinition { Objective = "Keep it green" }
            };
            return rig.Db.StandingOrders.CreateAsync(order, new StandingOrderRevision { StandingOrderId = order.Id, TenantId = employee.TenantId! });
        }

        private static async Task AttributionAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.Scheduler.TickAsync();
            await rig.DueAsync(order);
            Wake wake = await rig.OpenWakeAsync(order);
            Employee director = (await rig.Db.Employees.ReadAsync(rig.Fx.Director.Id))!;
            AssertNotNull(director.CurrentRevisionId);
            AssertEqual(director.CurrentRevisionId, wake.RevisionId);
            AssertEqual(rig.Fx.Vp.Id, wake.ExecutiveId, "the root of the tree");
            AssertEqual(WorkTriggerKindEnum.StandingOrder, wake.TriggerKind);

            Captain captain = await rig.Db.Captains.CreateAsync(new Captain("wake captain") { TenantId = order.TenantId, LoginId = "rlg_wake" });
            Turn turn = await rig.TurnForAsync(wake);
            turn.CaptainId = captain.Id;
            await rig.Db.Turns.CreateAsync(turn);
            Wake ended = await rig.Outcomes.SubmitAsync(rig.RunFor(turn, rig.Fx.Director), new WakeOutcomeRequest { WakeId = wake.Id, Outcome = WakeOutcomeEnum.Quiet, Summary = "Nothing new" });
            AssertEqual("rlg_wake", (await rig.Db.Wakes.ReadAsync(ended.Id))!.LoginId, "the login of the captain that ran it");
        }

        private static async Task WakeRateAsync(WakeRig rig)
        {
            rig.Settings.Guards.WakeRate.Limit = 2;
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.Scheduler.TickAsync();
            for (int i = 0; i < 2; i++)
            {
                Wake wake = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
                AssertEqual(WakeStateEnum.Running, wake.State, "within the rate");
                await rig.ReportAsync(wake, rig.Fx.Director, WakeOutcomeEnum.Quiet);
                rig.Clock.Advance(TimeSpan.FromMinutes(1));
            }

            Wake over = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
            AssertEqual(WakeStateEnum.Ended, over.State);
            AssertEqual(WakeOutcomeEnum.Skipped, over.Outcome, "skipped and counted");
            AssertContains("woke 2 times", over.Summary ?? "");
            AssertTrue(await rig.Db.GuardEvents.ExistsSinceAsync(GuardEnum.WakeRate, rig.Fx.Director.Id, rig.Now.AddHours(-1)), "a guard trip");
            AssertEqual(2, rig.Turns.Filed.Count, "no turn for the skipped wake");
            rig.Clock.Advance(TimeSpan.FromHours(1));
            Wake later = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
            AssertEqual(WakeStateEnum.Running, later.State, "the hour allows it again");
        }

        private static async Task FrozenAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            Freeze freeze = await rig.Db.Freezes.CreateAsync(new Freeze { TenantId = order.TenantId, Scope = FreezeScopeEnum.Employee, ScopeId = rig.Fx.Director.Id, Reason = "looking into it" });
            WakePass pass = await rig.DueAsync(order);
            AssertEqual(1, pass.Skipped);
            Wake skipped = (await rig.WakesOfAsync(order)).Single();
            AssertEqual(WakeOutcomeEnum.Skipped, skipped.Outcome);
            AssertContains("frozen", skipped.Summary ?? "");
            StandingOrder frozen = await rig.ReadAsync(order);
            AssertEqual(StandingOrderStateEnum.Frozen, frozen.State);
            AssertEqual(0, rig.Turns.Filed.Count);

            pass = await rig.DueAsync(order);
            AssertEqual(0, pass.Claimed, "a frozen order writes no wake while the freeze holds");
            AssertEqual(1, (await rig.WakesOfAsync(order)).Count);

            await rig.Db.Freezes.ReleaseAsync(freeze.Id, rig.Fx.Admin.UserId, null, "done", rig.Now);
            pass = await rig.DueAsync(order);
            AssertEqual(1, pass.Started, "it comes back when the freeze is released");
            AssertEqual(StandingOrderStateEnum.Active, (await rig.ReadAsync(order)).State);
        }

        private static async Task TakeoverAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            WakeScheduler second = rig.NewScheduler("admiral:second");
            AssertTrue((await rig.Scheduler.TickAsync()).HoldsLease, "the first holds the lease");
            AssertFalse((await second.TickAsync()).HoldsLease, "the second does not");

            // The first holder claims the wake and dies before it files the turn.
            rig.Clock.Advance(TimeSpan.FromMinutes(16));
            CrashRunOutcomeEnum crashed = await CrashRun.RunAsync(CrashPointNames.WakeItemPlanned, () => rig.Scheduler.TickAsync());
            AssertEqual(CrashRunOutcomeEnum.Crashed, crashed);
            Wake claimed = await rig.OpenWakeAsync(order);
            AssertEqual(WakeStateEnum.Claimed, claimed.State);
            AssertEqual("admiral:first", claimed.ClaimedBy);
            AssertEqual(1, claimed.Attempt);
            AssertEqual(0, rig.Turns.Filed.Count);

            await rig.Db.CoordinationLeases.ReleaseAsync(WakeScheduler.LeaseName, "admiral:first");
            WakePass pass = await second.TickAsync();
            AssertTrue(pass.HoldsLease, "the second takes the lease");
            AssertEqual(1, pass.TakenOver);
            Wake running = await rig.OpenWakeAsync(order);
            AssertEqual(WakeStateEnum.Running, running.State);
            AssertEqual("admiral:second", running.ClaimedBy);
            AssertEqual(2, running.Attempt);
            AssertEqual(claimed.InboxItemId, running.InboxItemId, "the item the first one planned");
            AssertEqual(1, rig.Turns.Filed.Count, "one turn");
            AssertEqual(1, (await rig.WakesOfAsync(order)).Count, "one wake row");

            claimed.State = WakeStateEnum.Ended;
            claimed.Outcome = WakeOutcomeEnum.Failed;
            AssertFalse(await rig.Db.Wakes.TryUpdateAsync(claimed, WakeStateEnum.Claimed, 1), "the first attempt can no longer write");
            await rig.ReportAsync(running, rig.Fx.Director, WakeOutcomeEnum.Quiet);
            AssertEqual(WakeOutcomeEnum.Quiet, (await rig.Db.Wakes.ReadAsync(running.Id))!.Outcome);
        }

        private static async Task RetentionAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.Scheduler.TickAsync();
            for (int i = 0; i < 8; i++)
            {
                Wake wake = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
                await rig.ReportAsync(wake, rig.Fx.Director, WakeOutcomeEnum.Quiet);
                rig.Clock.Advance(TimeSpan.FromMinutes(10));
            }

            Wake open = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
            rig.Clock.Advance(TimeSpan.FromDays(100));
            RetentionService retention = new RetentionService(rig.Db, rig.Settings, rig.Logging, () => rig.Now);
            AssertEqual(3, await retention.PruneWakesAsync(), "eight ended, five kept");
            List<Wake> left = await rig.WakesOfAsync(order);
            AssertEqual(6, left.Count);
            AssertTrue(left.Any(w => w.Id == open.Id), "the open wake stays");
            AssertEqual(0, await retention.PruneWakesAsync(), "nothing more");
            await rig.ReportAsync(open, rig.Fx.Director, WakeOutcomeEnum.Quiet);
            AssertEqual(1, await rig.Db.Wakes.DeleteEndedBeforeAsync(rig.Now.AddDays(1), 5, 1), "a page of one finds the wake past the five, not a kept one");
            rig.Settings.Retention.WakeRetentionDays = 0;
            AssertEqual(0, await retention.PruneWakesAsync(), "0 keeps them");
        }

        private static async Task RemoteAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Builder);
            await rig.Scheduler.TickAsync();
            Employee remote = (await rig.Db.Employees.ReadAsync(rig.Fx.Builder.Id))!;
            remote.RuntimeKind = EmployeeRuntimeKindEnum.Remote;
            await rig.Db.Employees.UpdateAsync(remote);

            StandingOrderRefusedException refused = await CatchAsync<StandingOrderRefusedException>(() => rig.Orders.CreateAsync(rig.Fx.Admin, new StandingOrderRequest { EmployeeId = remote.Id, Objective = "Watch the queue" }), "an order on a remote employee");
            AssertEqual(RemoteWakeRule.ErrorCode, refused.Code);
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find(RemoteWakeRule.ErrorCode), "registered");
            Wake wake = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
            AssertEqual(WakeOutcomeEnum.Skipped, wake.Outcome, "an order from before");
            AssertContains("remote employee", wake.Summary ?? "");
            AssertEqual(0, rig.Turns.Filed.Count, "no turn");
        }

        private static async Task RevisionsAsync(WakeRig rig)
        {
            StandingOrder own = await rig.Orders.CreateAsync(rig.Fx.RunOf(rig.Fx.Director), new StandingOrderRequest { EmployeeId = rig.Fx.Director.Id, Objective = "Watch my team's pull requests", State = StandingOrderStateEnum.Draft });
            AssertEqual(StandingOrderOriginEnum.Employee, own.Origin);
            AssertEqual(StandingOrderStateEnum.Draft, own.State);
            AssertNull(own.NextDueUtc, "a draft never comes due");
            AssertEqual("Watch my team's pull requests", own.Definition.Title);
            AssertEqual(rig.Fx.Director.Id, own.CreatedByEmployeeId);

            StandingOrder team = await rig.Orders.CreateAsync(rig.Fx.RunOf(rig.Fx.Director), new StandingOrderRequest { EmployeeId = "Builder", Objective = "Keep the build fast" });
            AssertEqual(StandingOrderOriginEnum.Manager, team.Origin);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Orders.CreateAsync(rig.Fx.RunOf(rig.Fx.Builder), new StandingOrderRequest { EmployeeId = rig.Fx.Director.Id, Objective = "x" }), "not below it");

            StandingOrder updated = await rig.Orders.UpdateAsync(rig.Fx.Admin, own.Id, new StandingOrderRequest { Healthy = "No pull request waits a day", MinIntervalMinutes = 60, Reason = "slower" });
            AssertEqual(2, updated.Revision);
            AssertEqual(60, updated.CurrentIntervalMinutes);
            StandingOrder active = await rig.Orders.ResumeAsync(rig.Fx.Admin, own.Id, "go");
            AssertEqual(StandingOrderStateEnum.Active, active.State);
            AssertEqual(rig.Now.AddMinutes(60), active.NextDueUtc);
            await AssertThrowsAsync<StandingOrderRefusedException>(() => rig.Orders.UpdateAsync(rig.Fx.Admin, own.Id, new StandingOrderRequest { MinIntervalMinutes = 1 }), "under the floor");
            await AssertThrowsAsync<ArgumentException>(() => rig.Orders.UpdateAsync(rig.Fx.Admin, own.Id, new StandingOrderRequest { EmployeeId = rig.Fx.Builder.Id }), "the employee cannot change");

            List<StandingOrderRevision> revisions = (await rig.Orders.EnumerateRevisionsAsync(rig.Fx.Admin, own.Id, new EnumerationQuery { MaxResults = 10, Order = EnumerationOrderEnum.CreatedAscending })).Objects;
            AssertEqual(3, revisions.Count);
            AssertEqual("Created", revisions[0].Change);
            AssertEqual(StandingOrderOriginEnum.Employee, revisions[0].Origin);
            AssertEqual(rig.Fx.Director.Id, revisions[0].EmployeeId);
            AssertEqual("Updated", revisions[1].Change);
            AssertEqual(StandingOrderOriginEnum.Person, revisions[1].Origin);
            AssertEqual("slower", revisions[1].Reason);
            AssertEqual("No pull request waits a day", revisions[1].Definition.Healthy);
            AssertEqual("Activated", revisions[2].Change);

            StandingOrderDetail detail = await rig.Orders.ReadAsync(rig.Fx.Admin, own.Id);
            AssertEqual("Director", detail.EmployeeName);
            AssertEqual(60, detail.MinIntervalMinutes);
            AssertEqual(1440, detail.MaxIntervalMinutes);
            EnumerationResult<StandingOrder> page = await rig.Orders.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery { MaxResults = 10 }, new StandingOrderCriteria { EmployeeId = rig.Fx.Builder.Id });
            AssertEqual(team.Id, page.Objects.Single().Id);
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Orders.ReadAsync(AuthContext.Authenticated("ten_other", "usr_other", false, true, "Test"), own.Id), "another tenant");
        }

        private static async Task<T> CatchAsync<T>(Func<Task> action, string label) where T : Exception
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (T expected)
            {
                return expected;
            }

            throw new AssertionException(label + ": expected " + typeof(T).Name);
        }

        private static string Refusal(StandingOrderDefinition definition, DateTime now)
        {
            try
            {
                StandingOrderSchedule.Check(definition, now);
            }
            catch (StandingOrderRefusedException refused)
            {
                return refused.Code;
            }

            throw new AssertionException("not refused");
        }

        private static TestCaseDescriptor Plain(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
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
