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
    /// One-time wakes (AG-16.11) on a fake clock: asked for from a conversation, a mission and by a person, the bounds and the
    /// number that may wait, one run across restarts and an Admiral that was off, a freeze that holds it, the wake rate, its
    /// lineage, cancelling, who reads the note, and the next wake of an employee.
    /// </summary>
    public sealed class OneTimeWakesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OneTimeWakes";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("asked_in_a_conversation", "An employee asks in a conversation: the wake waits, runs once at its time in that conversation and that lineage, and ends with its outcome", TestTags.Positive, ConversationAsync),
                Case("asked_in_a_mission", "A mission's employee asks: the turn runs in the employee's own thread and names the mission", TestTags.Positive, MissionAsync),
                Case("asked_by_a_person", "A person asks for an employee: the turn reads the note as the person's words, for that person", TestTags.Positive, PersonAsync),
                Case("bounds_and_limit", "A time in the past or over 30 days away, no time, no note and one wake too many are refused with their codes", TestTags.Negative, BoundsAsync),
                Case("only_itself", "An employee asks and cancels only for itself, another tenant finds nothing, and a person without a say in the employee cancels nothing", TestTags.Negative, OnlyItselfAsync),
                Case("admiral_was_off", "The Admiral was off at the time: it runs once when it is back", TestTags.Reliability, WasOffAsync),
                Case("crash_after_claim", "Stopped after the claim: the next Admiral runs the same wake once", TestTags.Reliability, rig => CrashAsync(rig, CrashPointNames.WakeClaimed)),
                Case("crash_after_item_planned", "Stopped after the item is planned: the next Admiral files that item once", TestTags.Reliability, rig => CrashAsync(rig, CrashPointNames.WakeItemPlanned)),
                Case("crash_after_turn_filed", "Stopped after the turn is filed: the next Admiral does not file it again", TestTags.Reliability, rig => CrashAsync(rig, CrashPointNames.WakeTurnFiled)),
                Case("fires_once_under_racing_passes", "Passes that run at the same time start it once", TestTags.Reliability, RaceAsync),
                Case("freeze_holds_it", "A freeze of the employee or of the lineage holds it, it says so, others go on, and it runs when the freeze ends", TestTags.Negative, FreezeAsync),
                Case("wake_rate_counts_it", "Over the hourly rate it is Skipped, the person is told, and waiting wakes do not count", TestTags.Negative, RateAsync),
                Case("cancelled_never_runs", "A cancelled wake never runs, cancelling again changes nothing, and one that runs cannot be cancelled", TestTags.Positive, CancelAsync),
                Case("closed_lineage", "When the asking work went quiet, the wake opens a lineage it caused; when a person closed it, the wake is Skipped", TestTags.Positive, ClosedLineageAsync),
                Case("note_stays_private", "What was asked in a person's conversation is left out for others who see the employee, and for the employee elsewhere", TestTags.Negative, PrivateAsync),
                Case("attention_tells_the_person", "Attention and an outcome that never came raise it with the person, and nothing is held", TestTags.Positive, AttentionAsync),
                Case("conversation_gone", "When the conversation was archived, the turn runs in the employee's own thread", TestTags.Negative, ConversationGoneAsync),
                Case("retention", "Ended one-time wakes are deleted after the retention, and a waiting one never", TestTags.Positive, RetentionAsync),
                Case("next_wake", "The next wake of an employee is the earliest of its orders and one-time wakes, with its triggers and drafts", TestTags.Positive, NextWakeAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "One-time wakes", cases);
        }

        private static async Task ConversationAsync(WakeRig rig)
        {
            List<WakeChange> changes = new List<WakeChange>();
            rig.Outcomes.OnChanged = changes.Add;
            AuthContext run = await ConversationRunAsync(rig);
            Wake asked = await AskAsync(rig, run, "Check whether build 41 is green", 60);
            AssertEqual(WakeStateEnum.Waiting, asked.State);
            AssertEqual(WakeSourceEnum.Once, asked.Source);
            AssertEqual("", asked.StandingOrderId, "it belongs to no order");
            AssertEqual(rig.Now.AddMinutes(60), asked.DueUtc);
            AssertEqual(rig.Fx.Admin.UserId, asked.RequestedByUserId);

            AssertEqual(0, (await rig.Scheduler.TickAsync()).Claimed, "not due yet");
            rig.Clock.Advance(TimeSpan.FromMinutes(61));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            Wake running = await WakeAsync(rig, asked);
            AssertEqual(WakeStateEnum.Running, running.State);
            AssertEqual(run.LineageId, running.LineageId, "the lineage that asked");
            EmployeeInboxItem filed = rig.Turns.Filed.Single();
            AssertEqual(run.ConversationId, filed.ConversationId, "where it was asked");
            AssertContains("Check whether build 41 is green", filed.Body);
            AssertContains("by yourself", filed.Body);
            AssertContains("tell the person there", filed.Body);
            AssertFalse(filed.Body.Contains("standing order", StringComparison.OrdinalIgnoreCase), filed.Body);

            Wake ended = await rig.ReportAsync(running, rig.Fx.Vp, WakeOutcomeEnum.Acted);
            AssertEqual(WakeStateEnum.Ended, ended.State);
            AssertEqual(WakeOutcomeEnum.Acted, ended.Outcome);
            rig.Clock.Advance(TimeSpan.FromDays(2));
            AssertEqual(0, (await rig.Scheduler.TickAsync()).Claimed, "once");
            AssertEqual(1, rig.Turns.Filed.Count);
            AssertEqual(0, rig.Desk.Raised.Count, "nobody is called when it went well");
            AssertEqual("Claimed,Running,Ended", String.Join(",", changes.Select(c => c.State)), "wake.changed");
        }

        private static async Task MissionAsync(WakeRig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Builder);
            run.MissionId = "msn_asking";
            Wake asked = await AskAsync(rig, run, "See if the flaky test came back", 30);
            AssertEqual("msn_asking", asked.MissionId);
            AssertNull(asked.ConversationId);
            rig.Clock.Advance(TimeSpan.FromMinutes(31));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            AssertContains("mission msn_asking", rig.Turns.Filed.Single().Body);
            AssertContains("file_report", rig.Turns.Filed.Single().Body);
        }

        private static async Task PersonAsync(WakeRig rig)
        {
            Wake asked = await rig.Orders.Once.ScheduleAsync(rig.Fx.Admin, new ScheduleWakeRequest { EmployeeId = rig.Fx.Director.Name, Note = "Look at the open pull requests", AtUtc = DateTime.SpecifyKind(rig.Now.AddHours(3), DateTimeKind.Unspecified) });
            AssertEqual(rig.Now.AddHours(3), asked.DueUtc, "a time without an offset is UTC");
            AssertEqual(rig.Fx.Director.Id, asked.EmployeeId);
            rig.Clock.Advance(TimeSpan.FromHours(4));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            Wake running = await WakeAsync(rig, asked);
            Lineage lineage = (await rig.Db.Lineages.ReadAsync(running.LineageId!))!;
            AssertEqual(LineageRootKindEnum.Schedule, lineage.RootKind);
            AssertEqual(asked.Id, lineage.RootReference);
            AssertTrue(lineage.People.Any(p => p.UserId == rig.Fx.Admin.UserId), "the person behind it");
            AssertContains("The person who asked for it says:", rig.Turns.Filed.Single().Body);
            AssertContains("Look at the open pull requests", rig.Turns.Filed.Single().Body);
        }

        private static async Task BoundsAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            AssertEqual(StandingOrderRefusedException.WakeTimeOutOfBounds, await RefusalAsync(() => AskAsync(rig, run, "x", 0)));
            AssertEqual(StandingOrderRefusedException.WakeTimeOutOfBounds, await RefusalAsync(() => AskAsync(rig, run, "x", 30 * 24 * 60 + 1)));
            AssertEqual(StandingOrderRefusedException.WakeTimeOutOfBounds, await RefusalAsync(() => rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "x", AtUtc = rig.Now.AddHours(-1) })));
            await AssertThrowsAsync<ArgumentException>(() => rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "x" }), "no time");
            await AssertThrowsAsync<ArgumentException>(() => rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "x", AfterMinutes = 5, AtUtc = rig.Now.AddHours(1) }), "both");
            await AssertThrowsAsync<ArgumentException>(() => AskAsync(rig, run, "  ", 5), "no note");
            await AssertThrowsAsync<ArgumentException>(() => AskAsync(rig, run, new string('x', OneTimeWakeService.MaxNoteLength + 1), 5), "a long note");

            rig.Settings.Wakes.MaxWaitingPerEmployee = 3;
            int made = (await Task.WhenAll(Enumerable.Range(0, 8).Select(async i =>
            {
                try
                {
                    await AskAsync(rig, run, "look " + i, 10 + i);
                    return 1;
                }
                catch (StandingOrderRefusedException refused) when (refused.Code == StandingOrderRefusedException.WakeLimitReached && refused.IsConflict)
                {
                    return 0;
                }
            }))).Sum();
            AssertEqual(3, made, "asks at the same moment cannot pass the limit");
            await AskAsync(rig, rig.Fx.RunOf(rig.Fx.Director), "another employee has places of its own", 10);
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find(StandingOrderRefusedException.WakeTimeOutOfBounds), "registered");
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find(StandingOrderRefusedException.WakeLimitReached), "registered");
        }

        private static async Task OnlyItselfAsync(WakeRig rig)
        {
            AuthContext builder = rig.Fx.RunOf(rig.Fx.Builder);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Orders.Once.ScheduleAsync(builder, new ScheduleWakeRequest { EmployeeId = rig.Fx.Director.Id, Note = "x", AfterMinutes = 5 }));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Orders.Once.ScheduleAsync(rig.Fx.RunOf(rig.Fx.Director), new ScheduleWakeRequest { EmployeeId = rig.Fx.Builder.Id, Note = "x", AfterMinutes = 5 }), "not even one below it");
            Wake directors = await AskAsync(rig, rig.Fx.RunOf(rig.Fx.Director), "mine", 5);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Orders.Once.CancelAsync(builder, directors.Id));
            AuthContext stranger = AuthorityFixture.AsPerson(rig.Fx.Employees.AdminB);
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Orders.Once.CancelAsync(stranger, directors.Id), "another tenant");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Orders.Once.ScheduleAsync(stranger, new ScheduleWakeRequest { EmployeeId = rig.Fx.Director.Id, Note = "x", AfterMinutes = 5 }), "another tenant");
            AuthContext member = AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Orders.Once.CancelAsync(member, directors.Id), "a person with no say in it");
            AssertEqual(WakeStateEnum.Waiting, (await WakeAsync(rig, directors)).State);
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            Wake scheduled = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Orders.Once.CancelAsync(rig.Fx.Admin, scheduled.Id), "a wake of an order");
        }

        private static async Task WasOffAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake asked = await AskAsync(rig, run, "look at it on Monday", 60);
            rig.Clock.Advance(TimeSpan.FromDays(5));
            WakeScheduler back = rig.NewScheduler("admiral:back");
            AssertEqual(1, (await back.TickAsync()).Started, "it runs late rather than never");
            Wake running = await WakeAsync(rig, asked);
            AssertEqual(asked.DueUtc, running.DueUtc, "the time it was due stays readable");
            await back.TickAsync();
            AssertEqual(1, rig.Turns.Filed.Count, "once");
        }

        private static async Task CrashAsync(WakeRig rig, string point)
        {
            AuthContext run = await ConversationRunAsync(rig);
            rig.Scheduler.LeaseTtl = TimeSpan.FromMilliseconds(400);
            Wake asked = await AskAsync(rig, run, "look again", 10);
            AssertTrue((await rig.Scheduler.TickAsync()).HoldsLease);
            rig.Clock.Advance(TimeSpan.FromMinutes(11));
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(point, () => rig.Scheduler.TickAsync()), point);
            AssertEqual(WakeStateEnum.Claimed, (await WakeAsync(rig, asked)).State);

            await Task.Delay(600);
            WakeScheduler next = rig.NewScheduler("admiral:restarted");
            WakePass pass = await next.TickAsync();
            AssertTrue(pass.HoldsLease, "the next Admiral takes the lease");
            AssertEqual(1, pass.Started);
            Wake running = await WakeAsync(rig, asked);
            AssertEqual(WakeStateEnum.Running, running.State);
            AssertEqual(run.ConversationId, rig.Turns.Filed.Single().ConversationId, "one turn, in the conversation");
            AssertEqual(run.LineageId, running.LineageId);
            await rig.ReportAsync(running, rig.Fx.Vp, WakeOutcomeEnum.Quiet);
            AssertEqual(0, (await next.TickAsync()).Started);
        }

        private static async Task RaceAsync(WakeRig rig)
        {
            Wake asked = await AskAsync(rig, await ConversationRunAsync(rig), "look", 5);
            await rig.Scheduler.TickAsync();
            rig.Clock.Advance(TimeSpan.FromMinutes(6));
            await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => rig.Scheduler.TickAsync()));
            AssertEqual(1, rig.Turns.Filed.Count);
            AssertEqual(WakeStateEnum.Running, (await WakeAsync(rig, asked)).State);
        }

        private static async Task FreezeAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake ofLineage = await AskAsync(rig, run, "held by its lineage", 5);
            Wake ofEmployee = await AskAsync(rig, rig.Fx.RunOf(rig.Fx.Director), "held by its employee", 6);
            Wake free = await AskAsync(rig, rig.Fx.RunOf(rig.Fx.Other), "goes on", 7);
            Freeze lineage = await rig.Db.Freezes.CreateAsync(new Freeze { TenantId = ofLineage.TenantId, Scope = FreezeScopeEnum.Lineage, ScopeId = run.LineageId!, Reason = "a loop" });
            Freeze employee = await rig.Db.Freezes.CreateAsync(new Freeze { TenantId = ofLineage.TenantId, Scope = FreezeScopeEnum.Employee, ScopeId = rig.Fx.Director.Id, Reason = "looking into it" });
            rig.Clock.Advance(TimeSpan.FromMinutes(10));
            WakePass pass = await rig.Scheduler.TickAsync();
            AssertEqual(2, pass.Waiting);
            AssertEqual(1, pass.Started, "the one behind them in the queue");
            AssertEqual(WakeStateEnum.Running, (await WakeAsync(rig, free)).State);
            Wake held = await WakeAsync(rig, ofEmployee);
            AssertEqual(WakeStateEnum.Waiting, held.State);
            AssertContains("looking into it", held.Summary ?? "");
            AssertTrue((await NextAsync(rig, rig.Fx.Director)).WakeId == ofEmployee.Id, "still its next wake");
            await rig.Scheduler.TickAsync();

            await rig.Db.Freezes.ReleaseAsync(employee.Id, rig.Fx.Admin.UserId, null, "done", rig.Now);
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started, "released");
            AssertNull((await WakeAsync(rig, ofEmployee)).Summary, "no longer held");
            await rig.Db.Freezes.ReleaseAsync(lineage.Id, rig.Fx.Admin.UserId, null, "done", rig.Now);
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started, "released");
            AssertEqual(3, rig.Turns.Filed.Count, "each once");
        }

        private static async Task RateAsync(WakeRig rig)
        {
            rig.Settings.Guards.WakeRate.Limit = 2;
            AuthContext run = rig.Fx.RunOf(rig.Fx.Director);
            List<Wake> asked = new List<Wake>();
            for (int i = 0; i < 4; i++) asked.Add(await AskAsync(rig, run, "look " + i, i < 3 ? 5 + i : 600));
            rig.Clock.Advance(TimeSpan.FromMinutes(10));
            WakePass pass = await rig.Scheduler.TickAsync();
            AssertEqual(2, pass.Started, "the waiting ones do not count against the rate");
            AssertEqual(1, pass.Skipped);
            Wake over = await WakeAsync(rig, asked[2]);
            AssertEqual(WakeOutcomeEnum.Skipped, over.Outcome);
            AssertContains("woke 2 times", over.Summary ?? "");
            AssertTrue(await rig.Db.GuardEvents.ExistsSinceAsync(GuardEnum.WakeRate, rig.Fx.Director.Id, rig.Now.AddHours(-1)), "a guard trip");
            AssertEqual("itm_" + over.Id, rig.Desk.Raised.Single(), "the person is told that it did not run");
            AssertEqual(WakeStateEnum.Waiting, (await WakeAsync(rig, asked[3])).State);
        }

        private static async Task CancelAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake own = await AskAsync(rig, run, "no longer needed", 5);
            Wake persons = await AskAsync(rig, run, "the person cancels it", 5);
            Wake runs = await AskAsync(rig, run, "this one runs", 5);
            Wake cancelled = await rig.Orders.Once.CancelAsync(run, own.Id);
            AssertEqual(WakeStateEnum.Ended, cancelled.State);
            AssertEqual(WakeOutcomeEnum.Skipped, cancelled.Outcome);
            AssertEqual("Cancelled by the employee.", cancelled.Summary);
            AssertEqual("Cancelled by a person.", (await rig.Orders.Once.CancelAsync(rig.Fx.Admin, persons.Id)).Summary);
            AssertEqual("Cancelled by a person.", (await rig.Orders.Once.CancelAsync(rig.Fx.Admin, persons.Id)).Summary, "again");
            rig.Clock.Advance(TimeSpan.FromMinutes(6));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            AssertContains("this one runs", rig.Turns.Filed.Single().Body);
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Orders.Once.CancelAsync(run, runs.Id));
            AssertEqual(0, rig.Desk.Raised.Count, "nobody is called about a cancelled one");
        }

        private static async Task ClosedLineageAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake quiet = await AskAsync(rig, run, "after it went quiet", 5);
            await rig.Db.Lineages.CloseAsync(run.LineageId!, null);
            AuthContext other = await ConversationRunAsync(rig);
            Wake stopped = await AskAsync(rig, other, "after a person closed it", 5);
            await rig.Db.Lineages.CloseAsync(other.LineageId!, rig.Fx.Admin.UserId);
            rig.Clock.Advance(TimeSpan.FromMinutes(6));
            WakePass pass = await rig.Scheduler.TickAsync();
            AssertEqual(1, pass.Started);
            AssertEqual(1, pass.Skipped);
            Lineage caused = (await rig.Db.Lineages.ReadAsync((await WakeAsync(rig, quiet)).LineageId!))!;
            AssertEqual(run.LineageId, caused.CausedByLineageId, "the work that asked stays its cause");
            AssertTrue(caused.People.Any(p => p.UserId == rig.Fx.Admin.UserId), "and its people stay behind it");
            AssertContains("closed the work", (await WakeAsync(rig, stopped)).Summary ?? "");
        }

        private static async Task PrivateAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake asked = await AskAsync(rig, run, "the salary question", 5);
            AssertEqual("the salary question", (await rig.Orders.ReadWakeAsync(rig.Fx.Admin, asked.Id)).Note, "the person it is for");
            AssertEqual("the salary question", (await ListAsync(rig, run)).Single().Note, "the employee where it asked");
            AuthContext member = AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA);
            AuthContext elsewhere = rig.Fx.RunOf(rig.Fx.Vp);
            elsewhere.ConversationId = "cnv_other_person";
            foreach (AuthContext caller in new[] { member, elsewhere, rig.Fx.RunOf(rig.Fx.Builder) })
            {
                Wake seen = await rig.Orders.ReadWakeAsync(caller, asked.Id);
                AssertTrue(seen.IsPrivate, "says that something is left out");
                AssertNull(seen.Note);
                AssertNull(seen.ConversationId);
                AssertNull((await ListAsync(rig, caller)).Single().Note, "in the list too");
            }

            NextWake next = await NextAsync(rig, rig.Fx.Vp);
            AssertEqual(asked.Id, next.WakeId);
            AssertNull(next.Title, "the tree shows everyone the time, not the note");
        }

        private static async Task AttentionAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake attention = await AskAsync(rig, run, "look", 5);
            rig.Clock.Advance(TimeSpan.FromMinutes(6));
            await rig.Scheduler.TickAsync();
            Wake ended = await rig.ReportAsync(await WakeAsync(rig, attention), rig.Fx.Vp, WakeOutcomeEnum.Attention, "main is red");
            AssertEqual("main is red", ended.Condition);
            AssertEqual("itm_" + attention.Id, rig.Desk.Raised.Single());
            Wake silent = await AskAsync(rig, run, "look again", 5);
            rig.Clock.Advance(TimeSpan.FromMinutes(6));
            await rig.Scheduler.TickAsync();
            await rig.EndSilentlyAsync(await WakeAsync(rig, silent), false);
            AssertEqual(WakeStateEnum.Ended, (await WakeAsync(rig, silent)).State);
            AssertEqual(2, rig.Desk.Raised.Count, "a turn that failed is not silent");
            AssertEqual("/wakes/" + silent.Id, WakeDesk.HrefOf(OneTimeWakeOrder.Of(silent)), "the link of the push");
        }

        private static async Task ConversationGoneAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake asked = await AskAsync(rig, run, "look", 5);
            Conversation conversation = (await rig.Db.Conversations.ReadByIdAsync(run.ConversationId!))!;
            conversation.Archived = true;
            await rig.Db.Conversations.UpdateAsync(conversation);
            rig.Clock.Advance(TimeSpan.FromMinutes(6));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            EmployeeInboxItem filed = rig.Turns.Filed.Single();
            AssertFalse(filed.ConversationId == run.ConversationId, "its own thread");
            AssertEqual(WakeStateEnum.Running, (await WakeAsync(rig, asked)).State);
        }

        private static async Task RetentionAsync(WakeRig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Director);
            Wake ended = await AskAsync(rig, run, "done soon", 5);
            Wake waiting = await AskAsync(rig, run, "held for long", 10);
            await rig.Orders.Once.CancelAsync(run, ended.Id);
            rig.Clock.Advance(TimeSpan.FromDays(100));
            RetentionService retention = new RetentionService(rig.Db, rig.Settings, rig.Logging, () => rig.Now);
            AssertEqual(1, await retention.PruneWakesAsync());
            AssertNull(await rig.Db.Wakes.ReadAsync(ended.Id));
            AssertEqual(WakeStateEnum.Waiting, (await WakeAsync(rig, waiting)).State);
        }

        private static async Task NextWakeAsync(WakeRig rig)
        {
            string tenant = rig.Fx.Admin.TenantId!;
            AssertEqual(0, (await rig.Db.Wakes.EnumerateNextAsync(tenant)).Count, "nothing wakes anybody");
            await rig.CreateAsync(rig.Fx.Director, r => r.State = StandingOrderStateEnum.Draft);
            NextWake next = await NextAsync(rig, rig.Fx.Director);
            AssertNull(next.DueUtc, "a draft wakes nobody");
            AssertEqual(1, next.Drafts);
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director, r => { r.Title = "Keep main green"; r.MinIntervalMinutes = 60; });
            next = await NextAsync(rig, rig.Fx.Director);
            AssertEqual(WakeSourceEnum.Schedule, next.Source);
            AssertEqual(order.Id, next.StandingOrderId);
            AssertEqual("Keep main green", next.Title);
            AssertEqual((await rig.ReadAsync(order)).NextDueUtc, next.DueUtc);
            Wake sooner = await AskAsync(rig, rig.Fx.RunOf(rig.Fx.Director), "sooner", 5);
            await AskAsync(rig, rig.Fx.RunOf(rig.Fx.Director), "later", 500);
            next = await NextAsync(rig, rig.Fx.Director);
            AssertEqual(WakeSourceEnum.Once, next.Source);
            AssertEqual(sooner.Id, next.WakeId);
            AssertNull(next.StandingOrderId);
            await rig.Db.Triggers.CreateAsync(new Trigger { TenantId = tenant, Name = "shop", Kind = TriggerKindEnum.GitHub, TargetKind = TriggerTargetKindEnum.Employee, EmployeeId = rig.Fx.Director.Id, EventTypes = new List<string> { "issues" }, Filter = "acme/shop", Enabled = true, CreatedByUserId = rig.Fx.Admin.UserId });
            AssertEqual(1, (await NextAsync(rig, rig.Fx.Director)).Triggers);
            await rig.Orders.PauseAsync(rig.Fx.Admin, order.Id, null);
            AssertEqual(1, (await NextAsync(rig, rig.Fx.Director)).Paused);
            AssertEqual(rig.Fx.Director.Id, (await rig.Db.Wakes.EnumerateNextAsync(tenant)).Single().EmployeeId, "only who has something");
        }

        // The run of the executive's turn in a person's conversation, in an open lineage of that person.
        private static async Task<AuthContext> ConversationRunAsync(WakeRig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            Conversation conversation = await rig.Db.Conversations.CreateAsync(new Conversation { TenantId = rig.Fx.Admin.TenantId, UserId = rig.Fx.Admin.UserId, EmployeeId = rig.Fx.Vp.Id, Title = "Builds" }).ConfigureAwait(false);
            LineageOpening opening = new LineageOpening { TenantId = rig.Fx.Admin.TenantId, RootKind = LineageRootKindEnum.Person, RootReference = conversation.Id, RootEmployeeId = rig.Fx.Vp.Id };
            opening.UserIds.Add(rig.Fx.Admin.UserId!);
            run.ConversationId = conversation.Id;
            run.LineageId = (await rig.Lineages.OpenAsync(opening).ConfigureAwait(false)).Id;
            return run;
        }

        private static Task<Wake> AskAsync(WakeRig rig, AuthContext run, string note, int minutes)
        {
            return rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = note, AfterMinutes = minutes });
        }

        private static async Task<string> RefusalAsync(Func<Task> action)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (StandingOrderRefusedException refused)
            {
                return refused.Code;
            }

            throw new AssertionException("not refused");
        }

        private static async Task<Wake> WakeAsync(WakeRig rig, Wake wake)
        {
            return (await rig.Db.Wakes.ReadAsync(wake.Id).ConfigureAwait(false))!;
        }

        private static async Task<List<Wake>> ListAsync(WakeRig rig, AuthContext caller)
        {
            return (await rig.Orders.EnumerateWakesAsync(caller, new EnumerationQuery(), new WakeCriteria { State = WakeStateEnum.Waiting }).ConfigureAwait(false)).Objects;
        }

        private static async Task<NextWake> NextAsync(WakeRig rig, Employee employee)
        {
            return (await rig.Db.Wakes.EnumerateNextAsync(employee.TenantId!, employee.Id).ConfigureAwait(false)).Single();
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
