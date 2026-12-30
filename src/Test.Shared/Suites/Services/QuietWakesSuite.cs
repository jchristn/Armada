namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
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
                Case("other_outcomes_post", "Acted, Attention, Escalated, Failed and no outcome at all post the reply once, unread", TestTags.Positive, OtherOutcomesAsync),
                Case("failed_turn_posts", "A turn that fails after it reported Quiet posts its error, and one that is stopped says so", TestTags.Negative, FailedTurnAsync),
                Case("proposal_posts", "A Quiet turn that made a proposal posts its reply", TestTags.Negative, ProposalAsync),
                Case("question_posts", "A Quiet turn that asked a question posts its reply", TestTags.Negative, QuestionAsync),
                Case("started_work_posts", "A Quiet turn that started work or changed something posts its reply; setting the next wake or keeping a note is no such change", TestTags.Negative, StartedWorkAsync),
                Case("other_notes_in_the_turn_post", "A turn that reads something else beside the wake posts its reply as always", TestTags.Negative, BesideAsync)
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

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(await Rig.CreateAsync(fx).ConfigureAwait(false)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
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
            internal async Task<Wake> RunAsync(Func<Turn, Task> during, bool byPerson = false)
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
                Wake asked = await Wakes.Orders.Once.ScheduleAsync(caller, new ScheduleWakeRequest { EmployeeId = Wakes.Fx.Vp.Id, Note = "Look whether it was approved", AfterMinutes = 10 }).ConfigureAwait(false);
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
