namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What a one-time wake posts in the conversation it runs in: nothing when the employee set it for itself and it ended Quiet,
    /// and its reply in every other case. The turns run through the real coordinator with a scripted captain, which reports the
    /// outcome while its turn runs.
    /// </summary>
    public sealed class QuietWakesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.QuietWakes";
        private const string Reply = "Still waiting. I look again at 11:17 UTC.";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("quiet_posts_nothing", "A Quiet wake of its own adds no message, no unread mark and no streamed text, and stays in the wake history", TestTags.Positive, QuietAsync),
                Case("nothing_is_shown_while_it_runs", "While such a wake runs, a client that opens the conversation sees that a turn runs and none of its text", TestTags.Positive, WhileItRunsAsync),
                Case("person_gets_an_answer", "A wake that a person asked for posts its reply, also when it ended Quiet", TestTags.Positive, PersonAsync),
                Case("conversation_reminder_gets_an_answer", "A reminder requested by a person in conversation still answers when the executive reports Quiet", TestTags.Negative, ConversationReminderAsync),
                Case("person_writes_while_a_wake_runs", "A person who asks for a check while the turn of a wake runs gets the answer, also when that turn set its own next wake after the message", TestTags.Negative, WritesWhileRunningAsync),
                Case("other_outcomes_post", "Acted, Attention, Escalated, Failed and no outcome at all post the reply once, unread", TestTags.Positive, OtherOutcomesAsync),
                Case("failed_turn_posts", "A turn that fails after it reported Quiet posts its error, and one that is stopped says so", TestTags.Negative, FailedTurnAsync),
                Case("redelivered_turn_without_outcome_posts", "A retry that never reports an outcome cannot reuse Quiet from the failed turn", TestTags.Reliability, RedeliveredAsync),
                Case("proposal_posts", "A Quiet turn that made a proposal posts its reply", TestTags.Negative, ProposalAsync),
                Case("question_posts", "A Quiet turn that asked a question posts its reply", TestTags.Negative, QuestionAsync),
                Case("started_work_posts", "A Quiet turn that started work or changed something posts its reply; setting the next wake or keeping a note is no such change", TestTags.Negative, StartedWorkAsync),
                Case("other_notes_in_the_turn_post", "A turn that reads something else beside the wake posts its reply as always", TestTags.Negative, BesideAsync),
                Case("several_wakes_in_one_turn", "A turn that reads two wakes is silent only when both are its own and both ended Quiet", TestTags.Negative, SeveralAsync),
                Case("unsure_posts", "When Armada cannot tell what a Quiet turn did, the reply is posted", TestTags.Negative, UnsureAsync),
                Case("employee_message_does_not_reset", "A message sent by a run is not a person's reset of one-time wake backoff", TestTags.Negative, EmployeeMessageAsync),
                Case("question_answer_resets", "Dismissing a question starts no turn and leaves the backoff, and answering one starts a turn at once and ends it", TestTags.Positive, QuestionAnswerAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Quiet wakes", cases);
        }

        private static async Task QuietAsync(Rig rig)
        {
            Wake wake = await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
            AssertEqual(WakeOutcomeEnum.Quiet, wake.Outcome);
            AssertEqual("Looked", wake.Summary, "the history keeps it");
            AssertNotNull(wake.TurnId);
            Conversation conversation = await rig.ConversationAsync();
            AssertEqual(0, (await rig.MessagesAsync()).Count, "no message");
            AssertEqual(0, conversation.MessageCount);
            AssertEqual(0, conversation.UnreadCount, "no unread mark");
            AssertEqual("", rig.EventsOf("conversation.message", "conversation.chunk", "conversation.thinking", "conversation.tool"), "nothing begins that would vanish");
            AssertEqual("turn.changed,turn.changed", rig.EventsOf("turn.changed"), "only that a turn ran");
            AssertEqual("", rig.Ended.Single(), "nobody that hears of the end gets a text to post");
            AssertEqual(TurnStateEnum.Finished, (await rig.Wakes.Db.Turns.ReadAsync(wake.TurnId!))!.State);
            AssertEqual(0, rig.Wakes.Desk.Raised.Count, "nobody is notified");
            AssertTrue(rig.Runner.Calls.Single().Prompt.Contains("It is not posted", StringComparison.Ordinal), "the prompt says so");
        }

        private static async Task WhileItRunsAsync(Rig rig)
        {
            ConversationTurnProgress? progress = new ConversationTurnProgress();
            string? active = null;
            await rig.RunAsync(turn =>
            {
                progress = rig.Turns.ActiveTurnProgress(rig.ConversationId);
                active = rig.Turns.ActiveTurnId(rig.ConversationId);
                return rig.ReportAsync(turn, WakeOutcomeEnum.Quiet);
            });
            AssertNotNull(active, "it can be stopped");
            AssertNull(progress, "no text that would disappear");
        }

        private static async Task PersonAsync(Rig rig)
        {
            Wake wake = await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet), byPerson: true);
            AssertEqual(WakeOutcomeEnum.Quiet, wake.Outcome);
            await rig.PostedAsync(Reply);
        }

        private static async Task ConversationReminderAsync(Rig rig)
        {
            await rig.Conversations.AppendMessageAsync(await rig.ConversationAsync(), new ConversationMessage
            {
                Role = ConversationMessageRoleEnum.User,
                ContentText = "Check the release in ten minutes and tell me even if nothing changed."
            }, false);
            rig.Runner.Reply = "I checked the release as you asked. Nothing changed.";
            Wake wake = await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet),
                note: "The person asked me to check the release in ten minutes and report even if nothing changed.");
            AssertEqual(WakeOutcomeEnum.Quiet, wake.Outcome);
            AssertEqual(1, (await rig.MessagesAsync()).Count(m => m.ContentText == rig.Runner.Reply),
                "the person requested this check, even though the employee called schedule_wake");

            // Messages are stamped with the real time, so the clock of the wakes goes there first.
            rig.Wakes.Clock.Advance(DateTime.UtcNow - rig.Wakes.Now);
            rig.Runner.Reply = "I looked again as you asked.";
            await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet), forPerson: true);
            AssertEqual(1, (await rig.MessagesAsync()).Count(m => m.ContentText == rig.Runner.Reply), "so does one it says a person asked for, long after the message");
            rig.Runner.Reply = "I looked by myself.";
            await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
            AssertEqual(0, (await rig.MessagesAsync()).Count(m => m.ContentText == rig.Runner.Reply), "and one of its own is silent");
        }

        private static async Task WritesWhileRunningAsync(Rig rig)
        {
            // Messages and turns are stamped with the real time: the first wake comes due just before it.
            rig.Wakes.Clock.Advance(DateTime.UtcNow - TimeSpan.FromMinutes(11) - rig.Wakes.Now);
            Wake? asked = null;
            Exception? failed = null;
            await rig.RunAsync(async turn =>
            {
                AskTurnStart sent = await rig.Turns.SendMessageAsync(rig.Wakes.Fx.Admin, rig.ConversationId,
                    new ConversationMessageSendRequest { Content = "Check the release in ten minutes and tell me even if nothing changed." }).ConfigureAwait(false);
                AssertEqual(202, sent.StatusCode, "the message waits for the running turn");
                await Task.Delay(20).ConfigureAwait(false);
                // DelayAsync sets and takes back a wake of its own, as the turn that looks does, with the clock at the real time.
                await rig.DelayAsync().ConfigureAwait(false);
                await rig.ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
                await Task.Delay(20).ConfigureAwait(false);
                rig.Runner.BeforeGate = _ =>
                {
                    try
                    {
                        Turn next = rig.Wakes.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).GetAwaiter().GetResult().Single();
                        AuthContext run = rig.RunOf(next);
                        run.ConversationId = rig.ConversationId;
                        rig.Wakes.Clock.Advance(DateTime.UtcNow - rig.Wakes.Now);
                        asked = rig.Wakes.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "Check the release and tell the person", AfterMinutes = 10 }).GetAwaiter().GetResult();
                    }
                    catch (Exception ex)
                    {
                        failed = ex;
                    }
                };
            }).ConfigureAwait(false);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Runner.Calls.Count == 2 && rig.Turns.ActiveTurnId(rig.ConversationId) == null && rig.Ended.Count == 2)), "the turn that reads the message ended");
            if (failed != null) throw new AssertionException("the captain's part failed: " + failed);
            AssertNotNull(asked, "it set the check");

            rig.Runner.Reply = "I checked the release as you asked. Nothing changed.";
            rig.Runner.BeforeGate = _ =>
            {
                Turn check = rig.Wakes.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).GetAwaiter().GetResult().Single();
                rig.ReportAsync(check, WakeOutcomeEnum.Quiet).GetAwaiter().GetResult();
            };
            rig.Wakes.Clock.Advance(asked!.DueUtc - rig.Wakes.Now + TimeSpan.FromSeconds(1));
            AssertEqual(1, (await rig.Wakes.Scheduler.TickAsync()).Started);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Runner.Calls.Count == 3 && rig.Turns.ActiveTurnId(rig.ConversationId) == null && rig.Ended.Count == 3)), "the check ended");
            AssertEqual(WakeOutcomeEnum.Quiet, (await rig.Wakes.Db.Wakes.ReadAsync(asked.Id))!.Outcome);
            AssertEqual(1, (await rig.MessagesAsync()).Count(m => m.ContentText == rig.Runner.Reply), "the person asked for this check, so it is answered");
        }

        private static async Task OtherOutcomesAsync(Rig rig)
        {
            int posted = 0;
            foreach (WakeOutcomeEnum? outcome in new WakeOutcomeEnum?[] { WakeOutcomeEnum.Acted, WakeOutcomeEnum.Attention, WakeOutcomeEnum.Escalated, WakeOutcomeEnum.Failed, null })
            {
                rig.Runner.Reply = "Reply for " + (outcome?.ToString() ?? "no outcome");
                Wake wake = await rig.RunAsync(turn => outcome == null ? Task.CompletedTask : rig.ReportAsync(turn, outcome.Value));
                AssertEqual(outcome ?? WakeOutcomeEnum.Unreported, wake.Outcome);
                posted++;
                List<ConversationMessage> messages = await rig.MessagesAsync();
                AssertEqual(posted, messages.Count, "one message for " + rig.Runner.Reply);
                AssertEqual(rig.Runner.Reply, messages[posted - 1].ContentText);
                AssertEqual(ConversationMessageRoleEnum.Assistant, messages[posted - 1].Role);
                AssertEqual(messages[posted - 1].Id, (await rig.Wakes.Db.Turns.ReadAsync(wake.TurnId!))!.ReplyMessageId, "the turn names it");
                AssertEqual(posted, (await rig.ConversationAsync()).UnreadCount, "unread");
                AssertEqual(rig.Runner.Reply, rig.Ended[posted - 1]);
            }
        }

        private static async Task FailedTurnAsync(Rig rig)
        {
            rig.Runner.Error = "The captain lost its login.";
            await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
            ConversationMessage failure = (await rig.MessagesAsync()).Single();
            AssertEqual(ConversationMessageKindEnum.Error, failure.Kind);
            AssertEqual("The captain lost its login.", failure.ContentText);

            rig.Runner.Error = null;
            await rig.RunAsync(async turn =>
            {
                await rig.ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
                await rig.Turns.CancelAsync(rig.Wakes.Fx.Admin, rig.ConversationId).ConfigureAwait(false);
            });
            AssertContains("Stopped before", (await rig.MessagesAsync()).Last().ContentText ?? "");
        }

        private static async Task RedeliveredAsync(Rig rig)
        {
            rig.Turns.Queue.Returns = new EmployeeInboxService(rig.Wakes.Db, rig.Wakes.Logging);
            rig.Runner.Error = "The captain lost its login after reporting Quiet.";
            Wake wake = await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
            EmployeeInboxItem item = (await rig.Wakes.Db.EmployeeInbox.ReadAsync(wake.InboxItemId!))!;
            AssertEqual(InboxItemStateEnum.Pending, item.State, "production retry policy returned the note");
            AssertNotNull(item.RedeliverUtc);
            string? firstTurn = wake.TurnId;
            AssertEqual(TurnStateEnum.Failed, (await rig.Wakes.Db.Turns.ReadAsync(firstTurn!))!.State);

            rig.Runner.BeforeGate = null;
            rig.Runner.Error = null;
            rig.Runner.Reply = "I retried the check, but did not submit an outcome.";
            rig.Wakes.Clock.Advance(item.RedeliverUtc!.Value - rig.Wakes.Now + TimeSpan.FromSeconds(1));
            rig.Turns.Queue.Time = rig.Wakes.Clock;
            // The turn that ends looks for the next one too, and may have started it already. Below there has to be one retry.
            await rig.Turns.StartNextAsync(rig.ConversationId);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Runner.Calls.Count == 2
                && rig.Turns.ActiveTurnId(rig.ConversationId) == null && rig.Ended.Count == 2)), "the retry ended");
            EmployeeInboxItem delivered = (await rig.Wakes.Db.EmployeeInbox.ReadAsync(wake.InboxItemId!))!;
            AssertEqual(InboxItemStateEnum.Done, delivered.State);
            AssertFalse(String.Equals(firstTurn, delivered.TurnId, StringComparison.Ordinal), "a different turn read the wake");
            AssertEqual(1, (await rig.MessagesAsync()).Count(m => m.ContentText == rig.Runner.Reply),
                "this turn reported no outcome, so its reply must be posted");
        }

        private static async Task ProposalAsync(Rig rig)
        {
            await rig.RunAsync(async turn =>
            {
                await rig.Wakes.Db.Proposals.CreateAsync(new Proposal { TenantId = turn.TenantId, UserId = rig.Wakes.Fx.Admin.UserId, ConversationId = rig.ConversationId, EmployeeId = turn.EmployeeId, TurnId = turn.Id, ToolName = "dispatch", ArgumentsText = "{}", SummaryText = "Fix the build" }).ConfigureAwait(false);
                await rig.ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
            });
            await rig.PostedAsync(Reply);
        }

        private static async Task QuestionAsync(Rig rig)
        {
            await rig.RunAsync(async turn =>
            {
                AuthContext run = rig.RunOf(turn);
                run.ConversationId = rig.ConversationId;
                ConversationQuestion question = new ConversationQuestion { Kind = ConversationQuestionKindEnum.YesNo, Question = "Shall I go on?" };
                await rig.Conversations.Questions.AskAsync(run, new List<ConversationQuestion?> { question }).ConfigureAwait(false);
                await rig.ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
            });
            AssertEqual(1, (await rig.MessagesAsync()).Count(m => m.ContentText == Reply), "the reply stands beside the card");
        }

        private static async Task StartedWorkAsync(Rig rig)
        {
            await rig.RunAsync(async turn =>
            {
                await rig.Wakes.Db.TrackedWork.CreateOrGetAsync(new TrackedWork { TenantId = turn.TenantId, UserId = turn.UserId, ConversationId = rig.ConversationId, EntityType = TrackedEntityTypeEnum.Mission, EntityId = "msn_started", Title = "Fix" }).ConfigureAwait(false);
                await rig.ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
            });
            AssertEqual(Reply, (await rig.MessagesAsync()).Single().ContentText, "it started work");

            await using AgentAuditService audit = new AgentAuditService(rig.Wakes.Db, rig.Wakes.Logging);
            rig.Turns.TurnActs = new AuditTurnActReader(audit, new ProposalTurnActReader(rig.Wakes.Db));
            await rig.RunAsync(async turn =>
            {
                await audit.RunAsync(rig.RunOf(turn), "assign_work", ResourceOperationEnum.Create, "{}", () => "gave work out", () => Task.FromResult<object>(new { Id = "tsk_1" })).ConfigureAwait(false);
                await rig.ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
            });
            AssertEqual(2, (await rig.MessagesAsync()).Count, "it gave work out");
            await rig.RunAsync(async turn =>
            {
                foreach (string tool in new[] { OneTimeWakeService.ScheduleTool, "update_memory", "armada_submit_wake_outcome" })
                    await audit.RunAsync(rig.RunOf(turn), tool, ResourceOperationEnum.Create, "{}", () => tool, () => Task.FromResult<object>(new { Id = "x" })).ConfigureAwait(false);
                await rig.ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
            });
            AssertEqual(2, (await rig.MessagesAsync()).Count, "these are no news");
        }

        private static async Task BesideAsync(Rig rig)
        {
            await rig.Wakes.Db.EmployeeInbox.TryCreateAsync(new EmployeeInboxItem { TenantId = rig.Wakes.Fx.Vp.TenantId!, EmployeeId = rig.Wakes.Fx.Vp.Id, ConversationId = rig.ConversationId, Kind = InboxItemKindEnum.Note, Body = "Something was approved." });
            await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
            await rig.PostedAsync(Reply);
        }

        private static async Task SeveralAsync(Rig rig)
        {
            await rig.RunTogetherAsync(false, WakeOutcomeEnum.Quiet, WakeOutcomeEnum.Quiet);
            AssertEqual(0, (await rig.MessagesAsync()).Count, "both found nothing");
            int posted = 0;
            foreach (WakeOutcomeEnum? second in new WakeOutcomeEnum?[] { WakeOutcomeEnum.Acted, null })
            {
                await rig.RunTogetherAsync(false, WakeOutcomeEnum.Quiet, second);
                AssertEqual(++posted, (await rig.MessagesAsync()).Count(m => m.ContentText == Reply), "Quiet beside " + (second?.ToString() ?? "no outcome"));
            }

            await rig.RunTogetherAsync(true, WakeOutcomeEnum.Quiet, WakeOutcomeEnum.Quiet);
            AssertEqual(++posted, (await rig.MessagesAsync()).Count(m => m.ContentText == Reply), "the person's wake is answered");
            AssertEqual(posted, (await rig.MessagesAsync()).Count, "and nothing else is posted");
        }

        private static async Task UnsureAsync(Rig rig)
        {
            rig.Turns.TurnActs = new UnreadableActs();
            Wake wake = await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
            AssertEqual(WakeOutcomeEnum.Quiet, wake.Outcome);
            await rig.PostedAsync(Reply);
        }

        private static async Task EmployeeMessageAsync(Rig rig)
        {
            for (int i = 0; i < 3; i++)
            {
                await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
                rig.Wakes.Clock.Advance(TimeSpan.FromHours(2));
            }

            rig.Wakes.Clock.Advance(DateTime.UtcNow - rig.Wakes.Now);
            AssertEqual(20.0, await rig.DelayAsync(), "three Quiet wakes require backoff");
            rig.Runner.BeforeGate = null;
            int turns = rig.Runner.Calls.Count;
            AuthContext employee = rig.Wakes.Fx.RunOf(rig.Wakes.Fx.Vp);
            employee.ConversationId = rig.ConversationId;
            AskTurnStart sent = await rig.Turns.SendMessageAsync(employee, rig.ConversationId,
                new ConversationMessageSendRequest { Content = "Automated status: still waiting." });
            AssertEqual(202, sent.StatusCode, "the run's message was accepted");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Runner.Calls.Count == turns + 1
                && rig.Turns.ActiveTurnId(rig.ConversationId) == null)), "the message turn ended");
            AssertEqual(20.0, await rig.DelayAsync(), "no person answered and no wake reported a non-Quiet outcome");
        }

        private static async Task QuestionAnswerAsync(Rig rig)
        {
            for (int i = 0; i < 3; i++)
            {
                await rig.RunAsync(turn => rig.ReportAsync(turn, WakeOutcomeEnum.Quiet));
                rig.Wakes.Clock.Advance(TimeSpan.FromHours(2));
            }

            // Messages are stamped with the real time, so the clock of the wakes goes there first.
            rig.Wakes.Clock.Advance(DateTime.UtcNow - rig.Wakes.Now);
            rig.Runner.BeforeGate = null;
            int turns = rig.Runner.Calls.Count;
            AuthContext person = rig.Wakes.Fx.Admin;
            QuestionAnswerService answers = new QuestionAnswerService(rig.Wakes.Db, rig.Conversations, rig.Turns);

            ConversationQuestionSet dismissed = await rig.AskPersonAsync();
            await answers.DismissAsync(person, rig.ConversationId, dismissed.Id);
            AssertNull(rig.Turns.ActiveTurnId(rig.ConversationId), "a dismissal starts nothing");
            AssertEqual(20.0, await rig.DelayAsync(), "and is no answer");

            ConversationQuestionSet asked = await rig.AskPersonAsync();
            AssertEqual(20.0, await rig.DelayAsync(), "an open question is no answer");
            await answers.AnswerAsync(person, rig.ConversationId, asked.Id, new ConversationQuestionAnswerRequest { Answers = new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 1 } } } });
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Runner.Calls.Count == turns + 1 && rig.Turns.ActiveTurnId(rig.ConversationId) == null)), "the answer starts one turn, with no wake due");
            AssertEqual(10.0, await rig.DelayAsync(), "the count starts again");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(await Rig.CreateAsync(fx).ConfigureAwait(false)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class UnreadableActs : ITurnActReader
        {
            public Task<List<TurnAct>> ReadAsync(Turn turn, int limit, CancellationToken token = default)
            {
                throw new InvalidOperationException("the audit cannot be read");
            }
        }

        // The wake services of an Admiral over the turns of its conversations.
        private sealed class Rig
        {
            private readonly List<AskRecordedEvent> _Events = new List<AskRecordedEvent>();

            private Rig(AuthorityFixture fx)
            {
                Wakes = new WakeRig(fx);
                Conversations = new ConversationService(fx.Db, Wakes.Settings, Wakes.Logging);
                Conversations.OnUserEvent = (tenantId, userId, eventType, payload) =>
                {
                    lock (_Events) _Events.Add(new AskRecordedEvent { TenantId = tenantId, UserId = userId, EventType = eventType, Payload = payload });
                };
                Turns = new AskTurnCoordinator(fx.Db, Conversations, Runner, new StubTurnDispatcher(fx.Db), new RunTokenService(fx.Db, Wakes.Logging), null, Wakes.Settings, Wakes.Logging);
                Turns.OnTurnEnded = async (turn, finished, text) =>
                {
                    Ended.Add(text);
                    await Wakes.Outcomes.OnTurnEndedAsync(turn, finished).ConfigureAwait(false);
                };
                Wakes.Scheduler.Turns = new ManagementTurns(fx.Db, Turns);
                Runner.Reply = Reply;
            }

            internal WakeRig Wakes { get; }

            internal ConversationService Conversations { get; }

            internal AskTurnCoordinator Turns { get; }

            internal StubAskTurnRunner Runner { get; } = new StubAskTurnRunner();

            internal List<string?> Ended { get; } = new List<string?>();

            internal string ConversationId { get; private set; } = "";

            internal static async Task<Rig> CreateAsync(AuthorityFixture fx)
            {
                Rig rig = new Rig(fx);
                Captain captain = await fx.Db.Captains.CreateAsync(new Captain("quiet-captain") { TenantId = fx.Admin.TenantId, UserId = fx.Admin.UserId }).ConfigureAwait(false);
                rig.ConversationId = (await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = fx.Admin.TenantId, UserId = fx.Admin.UserId, EmployeeId = fx.Vp.Id, CaptainId = captain.Id, Title = "Approval" }).ConfigureAwait(false)).Id;
                return rig;
            }

            internal AuthContext RunOf(Turn turn)
            {
                return Wakes.RunFor(turn, Wakes.Fx.Vp);
            }

            internal Task ReportAsync(Turn turn, WakeOutcomeEnum outcome)
            {
                return Wakes.Outcomes.SubmitAsync(RunOf(turn), new WakeOutcomeRequest { Outcome = outcome, Summary = "Looked", Condition = "It is stuck" });
            }

            // One wake from the ask to the end of its turn. The captain does what is given while its turn runs.
            internal async Task<Wake> RunAsync(Func<Turn, Task> during, bool byPerson = false, string note = "Look whether it was approved", bool? forPerson = null)
            {
                Exception? failed = null;
                Runner.BeforeGate = _ =>
                {
                    try
                    {
                        Turn turn = Wakes.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).GetAwaiter().GetResult().Single();
                        during(turn).GetAwaiter().GetResult();
                    }
                    catch (Exception ex)
                    {
                        failed = ex;
                    }
                };
                AuthContext caller = byPerson ? Wakes.Fx.Admin : Wakes.Fx.RunOf(Wakes.Fx.Vp);
                if (byPerson) await Wakes.Db.AgentTasks.SetThreadAsync(Wakes.Fx.Vp.Id, Wakes.Fx.Vp.TenantId, ConversationId).ConfigureAwait(false);
                else caller.ConversationId = ConversationId;
                Wake asked = await Wakes.Orders.Once.ScheduleAsync(caller, new ScheduleWakeRequest { EmployeeId = Wakes.Fx.Vp.Id, Note = note, AfterMinutes = 10, ForPerson = forPerson }).ConfigureAwait(false);
                Wakes.Clock.Advance(asked.DueUtc - Wakes.Now + TimeSpan.FromSeconds(1));
                AssertEqual(1, (await Wakes.Scheduler.TickAsync().ConfigureAwait(false)).Started);
                Wake wake = asked;
                await AskTestHarness.WaitUntilAsync(async () =>
                {
                    wake = (await Wakes.Db.Wakes.ReadAsync(asked.Id).ConfigureAwait(false))!;
                    return wake.State == WakeStateEnum.Ended && Turns.ActiveTurnId(ConversationId) == null;
                }).ConfigureAwait(false);
                if (failed != null) throw new AssertionException("the captain's part failed: " + failed);
                AssertEqual(WakeStateEnum.Ended, wake.State);
                // The last event follows the end of the turn.
                await AskTestHarness.WaitUntilAsync(() => Task.FromResult(EventsOf("turn.changed").Split(',').Length % 2 == 0)).ConfigureAwait(false);
                return wake;
            }

            // Two wakes that one turn reads: they come due while the turn of another wake runs, which ends Quiet itself.
            internal async Task RunTogetherAsync(bool secondByPerson, WakeOutcomeEnum? first, WakeOutcomeEnum? second)
            {
                List<Wake> both = new List<Wake>();
                int calls = Runner.Calls.Count;
                Exception? failed = null;
                await RunAsync(async turn =>
                {
                    AuthContext own = Wakes.Fx.RunOf(Wakes.Fx.Vp);
                    own.ConversationId = ConversationId;
                    if (secondByPerson) await Wakes.Db.AgentTasks.SetThreadAsync(Wakes.Fx.Vp.Id, Wakes.Fx.Vp.TenantId, ConversationId).ConfigureAwait(false);
                    foreach (AuthContext caller in new[] { own, secondByPerson ? Wakes.Fx.Admin : own })
                        both.Add(await Wakes.Orders.Once.ScheduleAsync(caller, new ScheduleWakeRequest { EmployeeId = Wakes.Fx.Vp.Id, Note = "Look", AfterMinutes = 300 }).ConfigureAwait(false));
                    Wakes.Clock.Advance(TimeSpan.FromMinutes(301));
                    AssertEqual(2, (await Wakes.Scheduler.TickAsync().ConfigureAwait(false)).Started);
                    await ReportAsync(turn, WakeOutcomeEnum.Quiet).ConfigureAwait(false);
                    Runner.BeforeGate = _ =>
                    {
                        try
                        {
                            Turn next = Wakes.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).GetAwaiter().GetResult().Single();
                            WakeOutcomeEnum?[] outcomes = { first, second };
                            for (int i = 0; i < 2; i++)
                            {
                                if (outcomes[i] != null) Wakes.Outcomes.SubmitAsync(RunOf(next), new WakeOutcomeRequest { WakeId = both[i].Id, Outcome = outcomes[i]!.Value, Summary = "Looked" }).GetAwaiter().GetResult();
                            }
                        }
                        catch (Exception ex)
                        {
                            failed = ex;
                        }
                    };
                }).ConfigureAwait(false);
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await Wakes.Db.Wakes.ReadAsync(both[0].Id).ConfigureAwait(false))!.State == WakeStateEnum.Ended
                    && (await Wakes.Db.Wakes.ReadAsync(both[1].Id).ConfigureAwait(false))!.State == WakeStateEnum.Ended && Turns.ActiveTurnId(ConversationId) == null).ConfigureAwait(false), "both ended");
                if (failed != null) throw new AssertionException("the captain's part failed: " + failed);
                AssertEqual(calls + 2, Runner.Calls.Count, "one turn read both");
                Wakes.Clock.Advance(TimeSpan.FromHours(2));
            }

            internal async Task<ConversationQuestionSet> AskPersonAsync()
            {
                // Asked by an earlier turn of the conversation, which is over.
                AuthContext run = RunOf(new Turn { TenantId = Wakes.Fx.Vp.TenantId!, EmployeeId = Wakes.Fx.Vp.Id, ConversationId = ConversationId });
                run.ConversationId = ConversationId;
                await Conversations.Questions.AskAsync(run, new List<ConversationQuestion?> { new ConversationQuestion { Kind = ConversationQuestionKindEnum.YesNo, Question = "Shall I go on?" } }).ConfigureAwait(false);
                return (await Conversations.Questions.ReadOpenAsync(await ConversationAsync().ConfigureAwait(false)).ConfigureAwait(false))!;
            }

            // How many minutes a wake asked for in ten is given now. It is taken back.
            internal async Task<double> DelayAsync()
            {
                AuthContext run = Wakes.Fx.RunOf(Wakes.Fx.Vp);
                run.ConversationId = ConversationId;
                // Later than whatever the database stamped meanwhile.
                if (DateTime.UtcNow > Wakes.Now) Wakes.Clock.Advance(DateTime.UtcNow - Wakes.Now);
                Wake asked = await Wakes.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "Look", AfterMinutes = 10, ForPerson = false }).ConfigureAwait(false);
                await Wakes.Orders.Once.CancelAsync(run, asked.Id).ConfigureAwait(false);
                return Math.Round((asked.DueUtc - asked.AskedUtc!.Value).TotalMinutes);
            }

            internal async Task<Conversation> ConversationAsync()
            {
                return (await Wakes.Db.Conversations.ReadByIdAsync(ConversationId).ConfigureAwait(false))!;
            }

            internal async Task<List<ConversationMessage>> MessagesAsync()
            {
                return (await Wakes.Db.ConversationMessages.EnumerateAsync(Wakes.Fx.Vp.TenantId!, ConversationId, null, 100).ConfigureAwait(false)).Messages;
            }

            internal async Task PostedAsync(string text)
            {
                AssertEqual(text, (await MessagesAsync().ConfigureAwait(false)).Single().ContentText);
                AssertEqual(1, (await ConversationAsync().ConfigureAwait(false)).UnreadCount, "unread");
            }

            internal string EventsOf(params string[] types)
            {
                lock (_Events) return String.Join(",", _Events.Where(e => types.Contains(e.EventType)).Select(e => e.EventType));
            }
        }
    }
}
