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
    /// lineage, cancelling, who reads the note, the next wake of an employee, and the backoff of wakes that keep finding nothing.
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
                Case("next_wake", "The next wake of an employee is the earliest of its orders and one-time wakes, with its triggers and drafts", TestTags.Positive, NextWakeAsync),
                Case("quiet_ones_back_off", "Three Quiet wakes in a row keep the time asked for; from the fourth on the delay doubles up to 240 minutes, the result says so, and a restart changes nothing", TestTags.Positive, BackOffAsync),
                Case("back_off_before_the_report", "A wake asked for before its turn reported counts that turn's wake as Quiet, and says so", TestTags.Positive, BackOffFirstAsync),
                Case("back_off_resets", "A message of the person, the answer to a proposal and every outcome but Quiet start the count again; a cancelled wake does not", TestTags.Positive, BackOffResetsAsync),
                Case("back_off_leaves_others", "A person's wake, another conversation and a longer delay are not moved", TestTags.Negative, BackOffOthersAsync),
                Case("back_off_counts_its_own", "A wake that never reported starts the count again, and a person's wake in between neither counts nor resets", TestTags.Negative, BackOffCountsAsync),
                Case("back_off_waits_for_an_outcome", "Two Quiet outcomes and a running wake do not establish three consecutive Quiet outcomes", TestTags.Negative, BackOffPendingOutcomeAsync),
                Case("back_off_history_survives_other_conversations", "Newer cancelled wakes in another conversation do not erase the Quiet streak", TestTags.Negative, BackOffHistoryAsync),
                Case("back_off_remembers_older_person_message", "Assistant messages cannot erase a person's reset of the Quiet streak", TestTags.Negative, BackOffMessageHistoryAsync),
                Case("person_reminder_is_kept", "A check that a person asked for in the conversation is stored as theirs: never delayed, no part of the count, and read so again after a restart", TestTags.Positive, PersonReminderAsync),
                Case("whose_idea_it_is", "When the executive does not say, the wakes its first turn after a person's message sets are the person's, all of them, and later ones its own", TestTags.Positive, WhoseIdeaAsync),
                Case("person_writes_while_a_wake_runs", "A check asked for by a person who wrote while the turn of a wake ran stays theirs, also when that turn set its own next wake after the message", TestTags.Negative, WritesWhileRunningAsync),
                Case("first_turn_decides_by_delivery", "The turn that a message was delivered to sets the person's check, also when the message came after it started or was given back by a turn that failed", TestTags.Reliability, DeliveredAsync),
                Case("unreported_end_moves_nothing", "A wake asked for before the running one ended without an outcome, or after the person wrote, keeps its time", TestTags.Negative, UnreportedEndAsync),
                Case("own_thread_backs_off", "In the employee's own thread, whose wakes name no conversation, the count holds as well", TestTags.Positive, OwnThreadAsync),
                Case("back_off_when_asked_first", "An executive that always asks for the next wake before it reports gets the same delays up to the cap", TestTags.Positive, AskedFirstAsync),
                Case("back_off_moves_only_what_waits", "A next wake that was cancelled stays cancelled, and one asked for in a person's wake moves only when that one ends Quiet", TestTags.Negative, MovesOnlyWaitingAsync),
                Case("back_off_waits_for_all_running", "While two wakes run, the first Quiet moves nothing: the outcome of the last one decides", TestTags.Negative, AllRunningAsync),
                Case("prompt_says_when_to_stay_silent", "The prompt of its own wake explains Quiet, the backoff and that nobody polls for a person's answer; a person's wake is always answered", TestTags.Positive, PromptAsync)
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

        private static async Task BackOffAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            List<int> delays = new List<int>();
            for (int i = 0; i < 9; i++)
            {
                // A service of its own each time, as after a restart: the count is in the stored wakes.
                OneTimeWakeService once = new StandingOrderService(rig.Db, rig.Settings, rig.Logging, rig.Scheduler, rig.Clock).Once;
                DateTime now = rig.Now;
                Wake asked = await once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "approved?", AfterMinutes = 10 });
                int delay = (int)Math.Round((asked.DueUtc - now).TotalMinutes);
                delays.Add(delay);
                AssertEqual(asked.DueUtc, (await WakeAsync(rig, asked)).DueUtc, "stored");
                if (delay == 10) AssertNull(asked.Summary);
                else
                {
                    AssertContains("Moved to " + asked.DueUtc.ToString("yyyy-MM-dd HH:mm") + " UTC", asked.Summary ?? "");
                    AssertContains("You asked for " + now.AddMinutes(10).ToString("yyyy-MM-dd HH:mm") + " UTC", asked.Summary ?? "");
                }

                await EndAsync(rig, asked, WakeOutcomeEnum.Quiet);
            }

            AssertEqual("10,10,10,20,40,80,160,240,240", String.Join(",", delays));
            Wake at = await rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "approved?", AtUtc = rig.Now.AddMinutes(10) });
            AssertEqual(rig.Now.AddMinutes(240), at.DueUtc, "a time instead of a delay");
        }

        private static async Task BackOffFirstAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            for (int i = 0; i < 2; i++) await EndAsync(rig, await AskAsync(rig, run, "approved?", 10), WakeOutcomeEnum.Quiet);
            Wake third = await AskAsync(rig, run, "approved?", 10);
            rig.Clock.Advance(TimeSpan.FromMinutes(11));
            await rig.Scheduler.TickAsync();
            Wake fourth = await AskAsync(rig, run, "approved?", 10);
            DateTime asked = rig.Now;
            AssertEqual(asked.AddMinutes(10), fourth.DueUtc, "two Quiet ones and one that runs are not three");
            AssertContains("Wake " + third.Id + " has not reported", fourth.Summary ?? "");
            AssertContains("moves to " + asked.AddMinutes(20).ToString("yyyy-MM-dd HH:mm") + " UTC", fourth.Summary ?? "", "the time after a Quiet one is known in advance");
            await rig.ReportAsync(await WakeAsync(rig, third), rig.Fx.Vp, WakeOutcomeEnum.Quiet);
            fourth = await WakeAsync(rig, fourth);
            AssertEqual(asked.AddMinutes(20), fourth.DueUtc, "asking before reporting is no way around it");
            AssertContains("Moved to " + fourth.DueUtc.ToString("yyyy-MM-dd HH:mm") + " UTC", fourth.Summary ?? "");
            await EndAsync(rig, fourth, WakeOutcomeEnum.Quiet);
            AssertEqual(rig.Now.AddMinutes(40), (await CancelledAsync(rig, run)).DueUtc, "and it goes on from the time it was moved to");
        }

        private static async Task BackOffResetsAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            string tenant = rig.Fx.Admin.TenantId!;
            await QuietAsync(rig, run, 3);
            Wake moved = await AskAsync(rig, run, "approved?", 10);
            AssertEqual(rig.Now.AddMinutes(20), moved.DueUtc);
            await rig.Orders.Once.CancelAsync(run, moved.Id);
            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc, "to cancel is no way around it");

            // The database stamps messages with the real time, so the clock of the wakes goes there first.
            rig.Clock.Advance(DateTime.UtcNow - rig.Now);
            await rig.Db.ConversationMessages.CreateAsync(new ConversationMessage { TenantId = tenant, UserId = rig.Fx.Admin.UserId, ConversationId = run.ConversationId!, Role = ConversationMessageRoleEnum.Assistant, ContentText = "Still waiting" }, false);
            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc, "its own message is no answer");
            await rig.Db.ConversationMessages.CreateAsync(new ConversationMessage { TenantId = tenant, UserId = rig.Fx.Admin.UserId, ConversationId = run.ConversationId!, Role = ConversationMessageRoleEnum.User, ContentText = "Soon" }, false);
            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "the person wrote");

            await QuietAsync(rig, run, 3);
            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc, "it counts again from there");
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            Proposal proposal = new Proposal { TenantId = tenant, UserId = rig.Fx.Admin.UserId, ConversationId = run.ConversationId!, EmployeeId = rig.Fx.Vp.Id, ToolName = "dispatch", ArgumentsText = "{}", SummaryText = "Fix it" };
            await rig.Db.Proposals.CreateAsync(proposal);
            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc, "a proposal that waits is no answer");
            proposal.Status = ProposalStatusEnum.Rejected;
            proposal.DecidedByUserId = rig.Fx.Admin.UserId;
            proposal.DecidedUtc = rig.Now;
            await rig.Db.Proposals.UpdateAsync(proposal);
            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "the person answered the proposal");

            foreach (WakeOutcomeEnum outcome in new[] { WakeOutcomeEnum.Acted, WakeOutcomeEnum.Attention, WakeOutcomeEnum.Escalated, WakeOutcomeEnum.Failed })
            {
                await QuietAsync(rig, run, 3);
                await EndAsync(rig, await AskAsync(rig, run, "approved?", 10), outcome);
                await QuietAsync(rig, run, 2);
                AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "after " + outcome);
            }
        }

        private static async Task BackOffOthersAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 4);
            Wake persons = await rig.Orders.Once.ScheduleAsync(rig.Fx.Admin, new ScheduleWakeRequest { EmployeeId = rig.Fx.Vp.Id, Note = "look", AfterMinutes = 10 });
            AssertEqual(rig.Now.AddMinutes(10), persons.DueUtc, "a person's");
            AssertEqual(rig.Now.AddMinutes(10), (await AskAsync(rig, await ConversationRunAsync(rig), "another conversation", 10)).DueUtc);
            Wake longer = await AskAsync(rig, run, "tomorrow", 1440);
            AssertEqual(rig.Now.AddMinutes(1440), longer.DueUtc, "a longer delay is kept");
            AssertNull(longer.Summary);
        }

        private static async Task BackOffCountsAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 2);
            ScheduleWakeRequest persons = new ScheduleWakeRequest { EmployeeId = rig.Fx.Vp.Id, Note = "look", AfterMinutes = 10 };
            await EndAsync(rig, await rig.Orders.Once.ScheduleAsync(rig.Fx.Admin, persons), WakeOutcomeEnum.Quiet);
            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "a person's Quiet wake is not its third");
            await QuietAsync(rig, run, 1);
            await EndAsync(rig, await rig.Orders.Once.ScheduleAsync(rig.Fx.Admin, persons), WakeOutcomeEnum.Acted);
            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc, "a person's Acted wake resets nothing");

            Wake silent = await AskAsync(rig, run, "approved?", 10);
            rig.Clock.Advance(silent.DueUtc - rig.Now + TimeSpan.FromHours(2));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            await rig.EndSilentlyAsync(await WakeAsync(rig, silent), true);
            AssertEqual(WakeOutcomeEnum.Unreported, (await WakeAsync(rig, silent)).Outcome);
            await QuietAsync(rig, run, 2);
            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "after Unreported");
        }

        private static async Task BackOffPendingOutcomeAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 2);
            Wake third = await AskAsync(rig, run, "check outside work", 10);
            rig.Clock.Advance(TimeSpan.FromMinutes(11));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            Wake fourth = await AskAsync(rig, run, "check outside work again", 10);
            await rig.ReportAsync(await WakeAsync(rig, third), rig.Fx.Vp, WakeOutcomeEnum.Acted);
            OneTimeWakeService restarted = new StandingOrderService(rig.Db, rig.Settings, rig.Logging, rig.Scheduler, rig.Clock).Once;
            Wake afterReset = await restarted.ScheduleAsync(run, new ScheduleWakeRequest { Note = "another check", AfterMinutes = 10 });
            AssertEqual(rig.Now.AddMinutes(10), afterReset.DueUtc, "the Acted outcome resets later scheduling");
            AssertEqual(fourth.AskedUtc!.Value.AddMinutes(10), (await WakeAsync(rig, fourth)).DueUtc,
                "the earlier request never had three Quiet outcomes and must not remain delayed");
        }

        private static async Task BackOffHistoryAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 3);
            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc);
            AuthContext elsewhere = await ConversationRunAsync(rig);
            for (int i = 0; i < 200; i++)
            {
                rig.Clock.Advance(TimeSpan.FromSeconds(1));
                await CancelledAsync(rig, elsewhere);
            }

            OneTimeWakeService restarted = new StandingOrderService(rig.Db, rig.Settings, rig.Logging, rig.Scheduler, rig.Clock).Once;
            Wake next = await restarted.ScheduleAsync(run, new ScheduleWakeRequest { Note = "approved?", AfterMinutes = 10 });
            AssertEqual(rig.Now.AddMinutes(20), next.DueUtc, "other conversations and cancelled wakes are not reset events");
        }

        private static async Task BackOffMessageHistoryAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 3);
            rig.Clock.Advance(DateTime.UtcNow - rig.Now);
            await rig.Db.ConversationMessages.CreateAsync(new ConversationMessage
            {
                TenantId = rig.Fx.Admin.TenantId!, UserId = rig.Fx.Admin.UserId,
                ConversationId = run.ConversationId!, Role = ConversationMessageRoleEnum.User, ContentText = "Please continue."
            }, false);
            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "the person's message resets the streak");
            for (int i = 0; i < 200; i++)
            {
                await rig.Db.ConversationMessages.CreateAsync(new ConversationMessage
                {
                    TenantId = rig.Fx.Admin.TenantId!, UserId = rig.Fx.Admin.UserId,
                    ConversationId = run.ConversationId!, Role = ConversationMessageRoleEnum.Assistant, ContentText = "Work update " + i
                }, false);
            }

            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "assistant messages do not undo the reset");
        }

        private static async Task PersonReminderAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 3);
            ScheduleWakeRequest request = new ScheduleWakeRequest { Note = "check the release", AfterMinutes = 10, ForPerson = true };
            for (int i = 0; i < 2; i++)
            {
                OneTimeWakeService once = new StandingOrderService(rig.Db, rig.Settings, rig.Logging, rig.Scheduler, rig.Clock).Once;
                Wake asked = await once.ScheduleAsync(run, request);
                AssertEqual(rig.Now.AddMinutes(10), asked.DueUtc, "a person waits for it");
                AssertNull(asked.Summary);
                Wake stored = await WakeAsync(rig, asked);
                AssertFalse(OneTimeWakeService.IsOwn(stored), "stored as a person's");
                AssertTrue(OneTimeWakeService.IsForPerson(stored));
                AssertEqual(rig.Fx.Admin.UserId, stored.SourceReference);
                AssertEqual(run.ConversationId, stored.ConversationId, "it answers there");
                string prompt = WakePrompt.BuildOnce(stored);
                AssertContains("Your note to yourself:\ncheck the release\n\nDo what it says now", prompt, "the note is its own");
                AssertContains("Your reply still goes to the person who asked", prompt);
                AssertFalse(prompt.Contains("not posted", StringComparison.Ordinal), prompt);
                await EndAsync(rig, asked, WakeOutcomeEnum.Quiet);
            }

            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc, "a Quiet one of the person neither counts nor resets");
            await EndAsync(rig, await rig.Orders.Once.ScheduleAsync(run, request), WakeOutcomeEnum.Acted);
            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, run)).DueUtc, "any other outcome resets");

            AuthContext second = await ConversationRunAsync(rig);
            for (int i = 0; i < 3; i++) await EndAsync(rig, await rig.Orders.Once.ScheduleAsync(second, request), WakeOutcomeEnum.Quiet);
            AssertEqual(rig.Now.AddMinutes(10), (await CancelledAsync(rig, second)).DueUtc, "three checks of a person are no polling");

            Wake mission = await rig.Orders.Once.ScheduleAsync(rig.Fx.RunOf(rig.Fx.Vp), request);
            AssertTrue(OneTimeWakeService.IsOwn(mission), "outside a conversation nobody waits");
        }

        private static async Task WhoseIdeaAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            ScheduleWakeRequest request = new ScheduleWakeRequest { Note = "check the release", AfterMinutes = 10 };
            AssertTrue(OneTimeWakeService.IsOwn(await rig.Orders.Once.ScheduleAsync(run, request)), "nobody wrote");

            rig.Clock.Advance(DateTime.UtcNow - rig.Now);
            await SayAsync(rig, run, false);
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            run.TurnId = await TurnAsync(rig, run);
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            for (int i = 0; i < 2; i++) AssertTrue(OneTimeWakeService.IsForPerson(await rig.Orders.Once.ScheduleAsync(run, request)), "each one of the turn that answers, " + i);
            request.ForPerson = false;
            AssertTrue(OneTimeWakeService.IsOwn(await rig.Orders.Once.ScheduleAsync(run, request)), "unless it says that it is its own idea");
            request.ForPerson = null;

            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            run.TurnId = await TurnAsync(rig, run);
            AssertTrue(OneTimeWakeService.IsOwn(await rig.Orders.Once.ScheduleAsync(run, request)), "a later turn looks again by itself");
            await SayAsync(rig, run, true);
            AssertTrue(OneTimeWakeService.IsOwn(await rig.Orders.Once.ScheduleAsync(run, request)), "a message of a run asks for nothing");
        }

        private static async Task WritesWhileRunningAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            rig.Clock.Advance(DateTime.UtcNow - TimeSpan.FromMinutes(1) - rig.Now);
            string looking = await TurnAsync(rig, run);
            await SayAsync(rig, run, false);
            rig.Clock.Advance(TimeSpan.FromMinutes(2));
            run.TurnId = looking;
            AssertTrue(OneTimeWakeService.IsOwn(await AskAsync(rig, run, "approved?", 10)), "the turn that runs has not read the message");

            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            run.TurnId = await TurnAsync(rig, run);
            Wake asked = await rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "check the release", AfterMinutes = 10 });
            AssertTrue(OneTimeWakeService.IsForPerson(asked), "the first turn that reads the message sets the person's check");

            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            run.TurnId = await TurnAsync(rig, run);
            AssertTrue(OneTimeWakeService.IsOwn(await rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "look again", AfterMinutes = 10 })), "a later turn looks again by itself");
        }

        private static async Task DeliveredAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            ScheduleWakeRequest request = new ScheduleWakeRequest { Note = "check the release", AfterMinutes = 10 };
            rig.Clock.Advance(DateTime.UtcNow - TimeSpan.FromMinutes(1) - rig.Now);
            // It started, and the message came before it read what waits.
            run.TurnId = await TurnAsync(rig, run);
            await SayAsync(rig, run, false);
            ConversationMessage said = (await rig.Db.ConversationMessages.ReadLastHumanAsync(rig.Fx.Admin.TenantId!, run.ConversationId!))!;
            EmployeeInboxItem item = new EmployeeInboxItem { TenantId = rig.Fx.Admin.TenantId!, EmployeeId = rig.Fx.Vp.Id, ConversationId = said.ConversationId, MessageId = said.Id };
            AssertTrue(await rig.Db.EmployeeInbox.TryCreateAsync(item));
            AssertTrue(await rig.Db.EmployeeInbox.TryDeliverAsync(item.Id, run.TurnId));
            rig.Clock.Advance(TimeSpan.FromMinutes(2));
            AssertTrue(OneTimeWakeService.IsForPerson(await rig.Orders.Once.ScheduleAsync(run, request)), "it read the message");

            // It fails, and the message is given to the next turn.
            AssertTrue(await rig.Db.EmployeeInbox.ReleaseAsync(item.Id));
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            run.TurnId = await TurnAsync(rig, run);
            AssertTrue(await rig.Db.EmployeeInbox.TryDeliverAsync(item.Id, run.TurnId));
            AssertTrue(OneTimeWakeService.IsForPerson(await rig.Orders.Once.ScheduleAsync(run, request)), "the retry answers the same message");

            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            run.TurnId = await TurnAsync(rig, run);
            AssertTrue(OneTimeWakeService.IsOwn(await rig.Orders.Once.ScheduleAsync(run, request)), "a later turn looks again by itself");
        }

        private static async Task UnreportedEndAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 2);
            Wake third = await StartAsync(rig, run);
            Wake next = await AskAsync(rig, run, "approved?", 10);
            await rig.EndSilentlyAsync(third, true);
            AssertEqual(next.DueUtc, (await WakeAsync(rig, next)).DueUtc, "Unreported");
            await rig.Orders.Once.CancelAsync(run, next.Id);

            await QuietAsync(rig, run, 2);
            third = await StartAsync(rig, run);
            next = await AskAsync(rig, run, "approved?", 10);
            rig.Clock.Advance(DateTime.UtcNow - rig.Now);
            await SayAsync(rig, run, false);
            await rig.ReportAsync(third, rig.Fx.Vp, WakeOutcomeEnum.Quiet);
            AssertEqual(next.DueUtc, (await WakeAsync(rig, next)).DueUtc, "the person wrote while it looked");
        }

        private static async Task OwnThreadAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            // The recorded management turns open a thread of their own at the first wake there, and none after it.
            await rig.Db.AgentTasks.SetThreadAsync(rig.Fx.Vp.Id, rig.Fx.Vp.TenantId, run.ConversationId!);
            await EndAsync(rig, await AskAsync(rig, run, "approved?", 10), WakeOutcomeEnum.Acted);
            await rig.Db.AgentTasks.SetThreadAsync(rig.Fx.Vp.Id, rig.Fx.Vp.TenantId, run.ConversationId!);
            await QuietAsync(rig, run, 2);
            Wake third = await StartAsync(rig, run);
            AssertNull(third.ConversationId, "its own thread is named nowhere");
            Wake next = await AskAsync(rig, run, "approved?", 10);
            DateTime asked = rig.Now;
            await rig.ReportAsync(third, rig.Fx.Vp, WakeOutcomeEnum.Quiet);
            AssertEqual(asked.AddMinutes(20), (await WakeAsync(rig, next)).DueUtc);
            await rig.Orders.Once.CancelAsync(run, next.Id);
            AssertEqual(rig.Now.AddMinutes(20), (await CancelledAsync(rig, run)).DueUtc);
        }

        private static async Task AskedFirstAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            Wake looks = await AskAsync(rig, run, "approved?", 10);
            List<double> delays = new List<double>();
            for (int i = 0; i < 9; i++)
            {
                delays.Add((looks.DueUtc - looks.AskedUtc!.Value).TotalMinutes);
                rig.Clock.Advance(looks.DueUtc - rig.Now + TimeSpan.FromHours(2));
                AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
                Wake next = await AskAsync(rig, run, "approved?", 10);
                AssertEqual(rig.Now.AddMinutes(10), next.DueUtc, "nothing is known yet");
                await rig.ReportAsync(await WakeAsync(rig, looks), rig.Fx.Vp, WakeOutcomeEnum.Quiet);
                looks = await WakeAsync(rig, next);
                AssertEqual(i >= 2, (looks.Summary ?? "").StartsWith("Moved to ", StringComparison.Ordinal), "the stored wake says that it moved, " + i);
            }

            AssertEqual("10,10,10,20,40,80,160,240,240", String.Join(",", delays));
        }

        private static async Task MovesOnlyWaitingAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            await QuietAsync(rig, run, 2);
            Wake third = await StartAsync(rig, run);
            Wake dropped = await AskAsync(rig, run, "approved?", 10);
            Wake kept = await AskAsync(rig, run, "approved?", 10);
            await rig.Orders.Once.CancelAsync(run, dropped.Id);
            await rig.ReportAsync(third, rig.Fx.Vp, WakeOutcomeEnum.Quiet);
            AssertEqual(kept.AskedUtc!.Value.AddMinutes(20), (await WakeAsync(rig, kept)).DueUtc, "the one that waits moved");
            dropped = await WakeAsync(rig, dropped);
            AssertEqual(WakeStateEnum.Ended, dropped.State);
            AssertEqual(dropped.AskedUtc!.Value.AddMinutes(10), dropped.DueUtc, "the cancelled one did not");
            AssertContains("Cancelled by the employee", dropped.Summary ?? "");
            await rig.Orders.Once.CancelAsync(run, kept.Id);

            foreach (WakeOutcomeEnum outcome in new[] { WakeOutcomeEnum.Quiet, WakeOutcomeEnum.Acted })
            {
                Wake persons = await StartAsync(rig, run, true);
                Wake next = await AskAsync(rig, run, "approved?", 10);
                AssertEqual(next.AskedUtc!.Value.AddMinutes(10), next.DueUtc, "the person's wake has not reported");
                await rig.ReportAsync(persons, rig.Fx.Vp, outcome);
                AssertEqual(next.AskedUtc!.Value.AddMinutes(outcome == WakeOutcomeEnum.Quiet ? 20 : 10), (await WakeAsync(rig, next)).DueUtc, "the person's wake ended " + outcome);
                await rig.Orders.Once.CancelAsync(run, next.Id);
            }
        }

        private static async Task AllRunningAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            foreach (WakeOutcomeEnum last in new[] { WakeOutcomeEnum.Acted, WakeOutcomeEnum.Quiet })
            {
                await QuietAsync(rig, run, 3);
                Wake first = await AskAsync(rig, run, "approved?", 300);
                Wake second = await AskAsync(rig, run, "approved?", 300);
                rig.Clock.Advance(TimeSpan.FromMinutes(301));
                AssertEqual(2, (await rig.Scheduler.TickAsync()).Started);
                Wake next = await AskAsync(rig, run, "approved?", 10);
                await rig.ReportAsync(await WakeAsync(rig, first), rig.Fx.Vp, WakeOutcomeEnum.Quiet);
                AssertEqual(next.DueUtc, (await WakeAsync(rig, next)).DueUtc, "the second has not reported");
                await rig.ReportAsync(await WakeAsync(rig, second), rig.Fx.Vp, last);
                AssertEqual(last == WakeOutcomeEnum.Quiet, (await WakeAsync(rig, next)).DueUtc > next.DueUtc, "the second ended " + last);
                await rig.Orders.Once.CancelAsync(run, next.Id);
            }
        }

        private static async Task<Wake> StartAsync(WakeRig rig, AuthContext run, bool forPerson = false)
        {
            Wake asked = await rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "approved?", AfterMinutes = 10, ForPerson = forPerson });
            rig.Clock.Advance(asked.DueUtc - rig.Now + TimeSpan.FromHours(2));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            return await WakeAsync(rig, asked);
        }

        private static Task SayAsync(WakeRig rig, AuthContext run, bool byRun)
        {
            return rig.Db.ConversationMessages.CreateAsync(new ConversationMessage { TenantId = rig.Fx.Admin.TenantId!, UserId = rig.Fx.Admin.UserId, ConversationId = run.ConversationId!, Role = ConversationMessageRoleEnum.User, ContentText = "Check the release in ten minutes", FromRun = byRun }, false);
        }

        private static async Task<string> TurnAsync(WakeRig rig, AuthContext run)
        {
            Turn turn = new Turn { TenantId = rig.Fx.Admin.TenantId!, EmployeeId = rig.Fx.Vp.Id, ConversationId = run.ConversationId!, CreatedUtc = rig.Now, StartedUtc = rig.Now };
            await rig.Db.Turns.CreateAsync(turn).ConfigureAwait(false);
            return turn.Id;
        }

        private static async Task PromptAsync(WakeRig rig)
        {
            AuthContext run = await ConversationRunAsync(rig);
            string own = WakePrompt.BuildOnce(await AskAsync(rig, run, "look", 10));
            AssertContains(OneTimeWakeService.NoPollingRule, own);
            AssertContains("approve or deny a proposal or answer ask_user", own);
            AssertContains("It is not posted anywhere", own);
            AssertContains("name only the time in the result", own);
            AssertContains(":\nlook\n\nDo what it says now", own, "the demo reads the note there");
            string persons = WakePrompt.BuildOnce(await rig.Orders.Once.ScheduleAsync(rig.Fx.Admin, new ScheduleWakeRequest { EmployeeId = rig.Fx.Vp.Id, Note = "look", AfterMinutes = 10 }));
            AssertFalse(persons.Contains("not posted", StringComparison.Ordinal), persons);
            AssertContains("an approval, a denial or an answer to ask_user starts your turn: never poll or schedule a wake for these", Armada.Server.Ask.ExecutiveTurnBuilder.ConversationInstructions, "every conversation turn is told");
            string? tool = null;
            Armada.Server.Mcp.Tools.McpStandingOrderTools.Register((name, description, schema, handler) => { if (name == OneTimeWakeService.ScheduleTool) tool = description; }, rig.Orders, rig.Outcomes);
            AssertContains("Not for a person's answer: approving, denying or answering ask_user starts your turn", tool ?? "", "and the tool says it");
        }

        private static async Task QuietAsync(WakeRig rig, AuthContext run, int count)
        {
            for (int i = 0; i < count; i++) await EndAsync(rig, await AskAsync(rig, run, "approved?", 10), WakeOutcomeEnum.Quiet);
        }

        // Ask for ten minutes, and take it back.
        private static async Task<Wake> CancelledAsync(WakeRig rig, AuthContext run)
        {
            Wake asked = await AskAsync(rig, run, "approved?", 10);
            await rig.Orders.Once.CancelAsync(run, asked.Id);
            return asked;
        }

        private static async Task EndAsync(WakeRig rig, Wake asked, WakeOutcomeEnum outcome)
        {
            // Two hours apart at least, so that the hourly rate has no part in it.
            rig.Clock.Advance(asked.DueUtc - rig.Now + TimeSpan.FromHours(2));
            AssertEqual(1, (await rig.Scheduler.TickAsync()).Started);
            await rig.ReportAsync(await WakeAsync(rig, asked), rig.Fx.Vp, outcome, WakeBackoff.Holds(outcome) ? "stuck" : null);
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
            return rig.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = note, AfterMinutes = minutes, ForPerson = false });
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
