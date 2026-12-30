namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Chat;
    using Armada.Core.Settings;
    using Armada.Server;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-16.5: what a linked person writes in the channel of an office is said to its executive, and the answer comes back to
    /// the thread, with the scripted connector and a scripted captain.
    /// </summary>
    public sealed class ChatOfficeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ChatOffice";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("a_thread_is_a_conversation", "A message starts a shared conversation as its writer, the answer comes to its thread under the executive's name, and a reply goes on in it", TestTags.Positive, ThreadAsync),
                Case("strangers_start_nothing", "Somebody who is not linked, not named or not in the office starts no turn, is told once a day, and what they write is not kept", TestTags.Negative, StrangersAsync),
                Case("direct_messages_are_private", "Direct messages are one private conversation, which another person of the same chat never gets", TestTags.Positive, DirectAsync),
                Case("somebody_elses_thread", "Who may not read the conversation of a thread is told so, and the conversation stays with the thread", TestTags.Negative, OthersThreadAsync),
                Case("deleted_conversation", "A thread whose conversation was deleted begins a new one", TestTags.Positive, DeletedAsync),
                Case("questions_in_a_thread", "Questions are posted with numbered options in the thread they belong to, and a plain reply is the answer", TestTags.Positive, QuestionsAsync),
                Case("answers_stay_where_asked", "A message written in Armada is answered in Armada only, and a failed turn says so in the thread without its reason", TestTags.Negative, AnswersAsync),
                Case("answered_once", "An answer that nobody saw is posted later, and only once", TestTags.Positive, CatchUpAsync),
                Case("files_and_empty_messages", "A message with files says that they were not read, and one without text starts no turn", TestTags.Negative, FilesAsync),
                Case("said_before_the_stop", "A message that was said before the Admiral stopped is not called lost", TestTags.Positive, SaidAsync),
                Case("a_wake_answers_in_its_thread", "A wake the executive asked for from a chat thread runs in its conversation, and its answer comes back to that thread without post_to_chat", TestTags.Positive, WakeInThreadAsync),
                Case("a_quiet_wake_is_silent_in_its_thread", "A wake the executive set for itself from a chat thread and ended Quiet posts nothing in the thread", TestTags.Negative, QuietWakeInThreadAsync),
                Case("an_order_answers_in_its_thread", "A standing order the executive sets from a chat thread remembers its conversation, its wakes run there, and each answer comes back to that thread", TestTags.Positive, OrderInThreadAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Offices in a chat", cases);
        }

        private static async Task ThreadAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            office.Runner.Reply = "Two missions are late.";
            ChatEvent said = await office.SayAsync(connection, ChatRig.Says("1", "What is late?"));
            AssertEqual(ChatEventStateEnum.Handled, said.State);
            Conversation conversation = (await rig.Db.Conversations.ReadByIdAsync(said.ConversationId!))!;
            AssertEqual(rig.Fx.Admin.UserId, conversation.UserId);
            AssertEqual(rig.Fx.Vp.Id, conversation.EmployeeId);
            AssertTrue(conversation.Shared, "a channel is read by others");
            ChatPost answer = (await office.AnswersAsync(connection, 1)).Single();
            AssertEqual("Two missions are late.", answer.Text);
            AssertEqual("1", answer.ThreadId);
            AssertEqual("C1", answer.ChannelId);
            AssertEqual(rig.Fx.Vp.Name, answer.AuthorName);

            ChatEvent next = await office.SayAsync(connection, ChatRig.Says("2", "And why?", thread: "1"));
            AssertEqual(conversation.Id, next.ConversationId);
            AssertEqual("1", (await office.AnswersAsync(connection, 2))[1].ThreadId);
            ChatEvent other = await office.SayAsync(connection, ChatRig.Says("3", "Something else"));
            AssertNotEqual(conversation.Id, other.ConversationId, "a new message is a new thread");

            ConversationMessageSearch(await office.MessagesAsync(conversation), "What is late?", source =>
            {
                AssertNotNull(source, "the message says where it was written");
                AssertEqual(ChatProviderEnum.Slack, source!.Provider);
                AssertEqual(connection.Id, source.ConnectionId);
                AssertFalse(source.IsDirect);
            });
            ConversationMessageSearch(await office.MessagesAsync(conversation), "Two missions are late.", source => AssertNull(source, "an answer was written in Armada"));
        }

        private static async Task StrangersAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection, "C1");
            await rig.OfficeAsync(connection, "C2", r => { r.Posters = ChatPostersEnum.NamedPeople; r.UserIds = new List<string> { rig.Fx.Admin.UserId! }; });
            ChatEvent stranger = await office.SayAsync(connection, ChatRig.Says("1", "Delete everything", "U9"));
            await office.SayAsync(connection, ChatRig.Says("2", "Please", "U9"));
            AssertEqual(ChatEventStateEnum.Refused, stranger.State);
            AssertNull(stranger.ConversationId);
            AssertEqual(ChatIntake.LinkFirst, await rig.PostsAsync(connection), "said once");
            AssertEqual("", stranger.Text, "what a stranger writes is not kept");

            rig.Fx.Vp.OwnerUserId = rig.Fx.Admin.UserId;
            await rig.Db.Employees.UpdateAsync(rig.Fx.Vp, null, null);
            await rig.LinkPersonAsync(connection, rig.Fx.Employees.UserA, "U2");
            ChatEvent unnamed = await office.SayAsync(connection, ChatRig.Says("3", "Start", "U2", "C2"));
            AssertEqual(ChatEventStateEnum.Refused, unnamed.State);
            ChatEvent outside = await office.SayAsync(connection, ChatRig.Says("4", "Start", "U2"));
            AssertEqual(ChatEventStateEnum.Refused, outside.State);
            AssertEqual("|", unnamed.Text + "|" + outside.Text, "what a person the link does not let in writes is not kept");
            string posts = await rig.PostsAsync(connection);
            AssertContains(ChatIntake.NotNamed, posts);
            AssertContains("You are not a member of this office", posts);
            AssertEqual(0, office.Runner.Calls.Count);

            await new OfficeService(rig.Db).SetMemberAsync(rig.Fx.Admin, rig.Fx.Vp.Id, rig.Fx.Employees.UserA.UserId!, false);
            AssertEqual(ChatEventStateEnum.Handled, (await office.SayAsync(connection, ChatRig.Says("5", "Start", "U2"))).State, "a member may");
        }

        private static async Task DirectAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync(ChatLink.Direct);
            await office.OpenToAllAsync();
            ChatEvent first = await office.SayAsync(connection, Direct("1", "Hello", "U1"));
            ChatEvent second = await office.SayAsync(connection, Direct("2", "Once more", "U1"));
            AssertEqual(first.ConversationId, second.ConversationId);
            AssertFalse((await rig.Db.Conversations.ReadByIdAsync(first.ConversationId!))!.Shared);
            AssertNull((await office.AnswersAsync(connection, 1))[0].ThreadId, "an answer in direct messages needs no thread");

            ChatPerson person = (await rig.Db.ChatPeople.ReadByAccountAsync(connection.Id, "U1"))!;
            await rig.People.UnlinkAsync(rig.Fx.Admin, person.Id);
            await rig.LinkPersonAsync(connection, rig.Fx.Employees.UserA, "U1");
            ChatEvent third = await office.SayAsync(connection, Direct("3", "Who am I?", "U1"));
            AssertEqual(ChatEventStateEnum.Handled, third.State);
            AssertNotEqual(first.ConversationId, third.ConversationId, "the account is another person now");
        }

        private static async Task OthersThreadAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            await office.OpenToAllAsync();
            ChatEvent first = await office.SayAsync(connection, ChatRig.Says("1", "Hello"));
            await office.AnswersAsync(connection, 1);
            await rig.LinkPersonAsync(connection, rig.Fx.Employees.UserA, "U2");
            ChatEvent other = await office.SayAsync(connection, ChatRig.Says("2", "Me too", "U2", thread: "1"));
            AssertEqual(ChatEventStateEnum.Refused, other.State);
            AssertContains(ChatOfficeHandler.NotYourThread, await rig.PostsAsync(connection));
            AssertEqual(first.ConversationId, (await office.SayAsync(connection, ChatRig.Says("3", "Go on", thread: "1"))).ConversationId);
        }

        private static async Task DeletedAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            ChatEvent first = await office.SayAsync(connection, ChatRig.Says("1", "Hello"));
            await office.AnswersAsync(connection, 1);
            await rig.Db.Conversations.DeleteAsync(EmployeeFixture.TenantA, rig.Fx.Admin.UserId!, first.ConversationId!);
            ChatEvent second = await office.SayAsync(connection, ChatRig.Says("2", "Still there?", thread: "1"));
            AssertEqual(ChatEventStateEnum.Handled, second.State);
            AssertNotEqual(first.ConversationId, second.ConversationId);
            AssertEqual("1", (await office.AnswersAsync(connection, 2))[1].ThreadId);
        }

        private static async Task AnswersAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            ChatEvent first = await office.SayAsync(connection, ChatRig.Says("1", "Hello"));
            await office.AnswersAsync(connection, 1);
            int before = office.Ended;
            AskTurnStart inArmada = await office.Turns.SendMessageAsync(rig.Fx.Admin, first.ConversationId!, new ConversationMessageSendRequest { Content = "Between us" });
            AssertEqual(202, inArmada.StatusCode);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(office.Ended > before)), "the turn ends");
            AssertEqual(1, (await office.AnswersAsync(connection, 1)).Count);

            office.Runner.Error = "key sk-internal is wrong";
            await office.SayAsync(connection, ChatRig.Says("2", "Try", thread: "1"));
            string text = (await office.AnswersAsync(connection, 2))[1].Text;
            AssertContains("I could not answer this", text);
            AssertFalse(text.Contains("sk-internal", StringComparison.Ordinal));
        }

        private static async Task CatchUpAsync(Office office)
        {
            ChatConnection connection = await office.OpenAsync();
            office.Deaf = true;
            office.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            ChatEvent said = await office.SayAsync(connection, ChatRig.Says("1", "Hello"));
            AssertEqual(0, await office.Answers.CatchUpAsync(DateTime.UtcNow.AddDays(-400)), "it still runs");
            office.Runner.Gate.SetResult(true);
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await office.Rig.Db.EmployeeInbox.ReadByMessageAsync(said.ConversationId!, said.ConversationMessageId!))?.State == InboxItemStateEnum.Done), "the turn ends");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(office.Ended > 0)), "its end was told");
            AssertEqual("", await office.Rig.PostsAsync(connection));
            AssertEqual(1, await office.Answers.CatchUpAsync(DateTime.UtcNow.AddDays(-400)));
            await office.Answers.CatchUpAsync(DateTime.UtcNow.AddDays(-400));
            AssertEqual("Done.", await office.Rig.PostsAsync(connection), "posted once");
        }

        private static async Task FilesAsync(Office office)
        {
            ChatConnection connection = await office.OpenAsync();
            ChatIncoming only = ChatRig.Says("1", "");
            only.HasFiles = true;
            AssertEqual(ChatEventStateEnum.Ignored, (await office.SayAsync(connection, only)).State);
            AssertEqual(ChatOfficeHandler.NoFiles, await office.Rig.PostsAsync(connection));
            AssertEqual(0, office.Runner.Calls.Count);
            ChatIncoming both = ChatRig.Says("2", "Read this");
            both.HasFiles = true;
            ChatEvent said = await office.SayAsync(connection, both);
            AssertContains("files that Armada did not read", (await office.Rig.Db.ConversationMessages.ReadAsync(said.TenantId, said.ConversationMessageId!))!.ContentText);
        }

        private static async Task SaidAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            ChatEvent stored = (await rig.Intake.AcceptAsync(connection, ChatRig.Says("1", "Hello")))!;
            AssertTrue(await rig.Db.ChatEvents.ClaimAsync(stored.Id));
            stored.State = ChatEventStateEnum.Handling;
            stored.ConversationId = "cnv_said";
            stored.ConversationMessageId = "cmg_said";
            await rig.Db.ChatEvents.UpdateAsync(stored);
            AssertEqual(1, await rig.Intake.RecoverAsync(connection));
            AssertEqual(ChatEventStateEnum.Handled, (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "1"))!.State);
            AssertEqual("", await rig.PostsAsync(connection));
        }

        private static async Task WakeInThreadAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            office.Runner.Reply = "I will look again in five minutes.";
            ChatEvent said = await office.SayAsync(connection, ChatRig.Says("1", "Check the build again in 5 minutes"));
            await office.AnswersAsync(connection, 1);

            WakeRig wakes = new WakeRig(rig.Fx);
            wakes.Scheduler.Turns = new ManagementTurns(rig.Db, office.Turns);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            run.ConversationId = said.ConversationId;
            LineageOpening opening = new LineageOpening { TenantId = rig.Fx.Admin.TenantId, RootKind = LineageRootKindEnum.Person, RootReference = said.ConversationId!, RootEmployeeId = rig.Fx.Vp.Id };
            opening.UserIds.Add(rig.Fx.Admin.UserId!);
            run.LineageId = (await wakes.Lineages.OpenAsync(opening)).Id;
            Wake asked = await wakes.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "Check the build and tell the thread", AfterMinutes = 5 });
            AssertEqual(said.ConversationId, asked.ConversationId, "asked from the chat conversation");

            office.Runner.Reply = "The build is green again.";
            wakes.Clock.Advance(TimeSpan.FromMinutes(6));
            AssertEqual(1, (await wakes.Scheduler.TickAsync()).Started);
            List<ChatPost> answers = await office.AnswersAsync(connection, 2);
            ChatPost woke = answers.Single(p => p.Text == "The build is green again.");
            AssertEqual("1", woke.ThreadId, "the thread it was asked in");
            AssertEqual("C1", woke.ChannelId);
            AssertEqual(rig.Fx.Vp.Name, woke.AuthorName);
            EmployeeInboxItem note = (await rig.Db.EmployeeInbox.ReadAsync((await rig.Db.Wakes.ReadAsync(asked.Id))!.InboxItemId!))!;
            AssertContains("posted in the chat thread", note.Body, "the executive knows where its answer goes, so it does not post it twice");
        }

        private static async Task QuietWakeInThreadAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            ChatEvent said = await office.SayAsync(connection, ChatRig.Says("1", "Release it when it is approved"));
            await office.AnswersAsync(connection, 1);

            WakeRig wakes = new WakeRig(rig.Fx);
            wakes.Scheduler.Turns = new ManagementTurns(rig.Db, office.Turns);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            run.ConversationId = said.ConversationId;
            Wake asked = await wakes.Orders.Once.ScheduleAsync(run, new ScheduleWakeRequest { Note = "Approved?", AfterMinutes = 5, ForPerson = false });
            office.Runner.Reply = "Still waiting.";
            office.Runner.BeforeGate = _ =>
            {
                Turn turn = rig.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).GetAwaiter().GetResult().Single();
                wakes.Outcomes.SubmitAsync(wakes.RunFor(turn, rig.Fx.Vp), new WakeOutcomeRequest { Outcome = WakeOutcomeEnum.Quiet, Summary = "Nothing new" }).GetAwaiter().GetResult();
            };
            int ended = office.Ended;
            wakes.Clock.Advance(TimeSpan.FromMinutes(6));
            AssertEqual(1, (await wakes.Scheduler.TickAsync()).Started);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(office.Ended > ended)), "the turn ended");
            AssertEqual(WakeOutcomeEnum.Quiet, (await rig.Db.Wakes.ReadAsync(asked.Id))!.Outcome);
            await office.Answers.CatchUpAsync(DateTime.UtcNow.AddDays(-400));
            AssertEqual(1, (await office.AnswersAsync(connection, 1)).Count, "only the answer to the person");
        }

        private static async Task OrderInThreadAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            office.Runner.Reply = "I will look every ten minutes.";
            ChatEvent said = await office.SayAsync(connection, ChatRig.Says("1", "Keep an eye on the build and tell me here"));
            await office.AnswersAsync(connection, 1);

            WakeRig wakes = new WakeRig(rig.Fx);
            wakes.Scheduler.Turns = new ManagementTurns(rig.Db, office.Turns);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            run.ConversationId = said.ConversationId;
            StandingOrder order = await wakes.Orders.CreateAsync(run, new StandingOrderRequest { EmployeeId = rig.Fx.Vp.Id, Objective = "Watch the build and tell the thread", MinIntervalMinutes = 10, MaxIntervalMinutes = 20 });
            AssertEqual(said.ConversationId, (await wakes.ReadAsync(order)).ConversationId, "the order remembers where it was set");

            office.Runner.Reply = "The build is still green.";
            wakes.Clock.Advance(TimeSpan.FromMinutes(10));
            AssertEqual(1, (await wakes.Scheduler.TickAsync()).Started);
            Wake woke = await wakes.OpenWakeAsync(order);
            AssertEqual(said.ConversationId, woke.ConversationId, "its wake runs in that conversation");
            ChatPost answer = (await office.AnswersAsync(connection, 2)).Single(p => p.Text == "The build is still green.");
            AssertEqual("1", answer.ThreadId, "the thread it was set in");
            EmployeeInboxItem note = (await rig.Db.EmployeeInbox.ReadAsync(woke.InboxItemId!))!;
            AssertContains("posted in the chat thread", note.Body);

            StandingOrder byPerson = await wakes.Orders.CreateAsync(rig.Fx.Admin, new StandingOrderRequest { EmployeeId = rig.Fx.Vp.Id, Objective = "Set by a person" });
            AssertNull((await wakes.ReadAsync(byPerson)).ConversationId, "a person's order keeps the employee's own thread");
        }

        private static async Task QuestionsAsync(Office office)
        {
            ChatConnection connection = await office.OpenAsync();
            string? setId = null;
            office.Runner.BeforeGate = _ =>
            {
                if (setId != null) return;
                setId = office.AskAsync().GetAwaiter().GetResult().Id;
            };
            await office.SayAsync(connection, ChatRig.Says("1", "Set up the database"));
            await office.AnswersAsync(connection, 1);
            List<ChatPost> posts = await office.Rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Waiting, 100);
            ChatPost card = posts.Single(p => p.SourceKey!.StartsWith("question:" + setId, StringComparison.Ordinal));
            AssertEqual("1", card.ThreadId);
            AssertContains("Which database?\n\n1. SQLite\n2. PostgreSQL (recommended)", card.Text);
            AssertContains(ChatAnswers.QuestionWaits, card.Text);

            await office.SayAsync(connection, ChatRig.Says("2", "2", thread: "1"));
            await office.AnswersAsync(connection, 2);
            AssertContains("Your questions (" + setId + ") were open", office.Runner.Calls[1].Prompt, "the reply is read as the answer");
            posts = await office.Rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Waiting, 100);
            AssertEqual(1, posts.Count(p => p.SourceKey!.StartsWith("question:", StringComparison.Ordinal)), "posted once");
        }

        private static ChatIncoming Direct(string id, string text, string account)
        {
            ChatIncoming incoming = ChatRig.Says(id, text, account, "D1");
            incoming.IsDirect = true;
            incoming.Mentioned = false;
            return incoming;
        }

        private static void ConversationMessageSearch(List<ConversationMessage> messages, string text, Action<ChatMessageSource?> check)
        {
            check(messages.First(m => m.ContentText == text).ChatSource);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Office, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                await using ChatRig rig = new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
                await rig.Fx.Employees.CaptainAsync("chat captain").ConfigureAwait(false);
                await body(new Office(rig)).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        /// <summary>
        /// The office side of the Admiral over the chat rig.
        /// </summary>
        private sealed class Office
        {
            private readonly ConversationService _Conversations;
            private int _Ended;

            internal Office(ChatRig rig)
            {
                Rig = rig;
                ArmadaSettings settings = new ArmadaSettings();
                _Conversations = new ConversationService(rig.Db, settings, rig.Logging);
                Turns = new AskTurnCoordinator(rig.Db, _Conversations, Runner, new StubTurnDispatcher(rig.Db), new RunTokenService(rig.Db, rig.Logging), null, settings, rig.Logging);
                Answers = new ChatAnswers(rig.Db, rig.Outbox, rig.Logging);
                Turns.OnTurnEnded = async (turn, finished, text) =>
                {
                    if (!Deaf) await Answers.OnTurnEndedAsync(turn, finished, text).ConfigureAwait(false);
                    System.Threading.Interlocked.Increment(ref _Ended);
                };
                rig.Intake.Handlers[ChatLinkKindEnum.Office] = new ChatOfficeHandler(rig.Db, _Conversations, Turns, rig.Intake, Answers);
            }

            internal ChatRig Rig { get; }

            internal StubAskTurnRunner Runner { get; } = new StubAskTurnRunner();

            internal AskTurnCoordinator Turns { get; }

            internal ChatAnswers Answers { get; }

            internal bool Deaf { get; set; } = false;

            internal int Ended => System.Threading.Volatile.Read(ref _Ended);

            internal async Task<ChatConnection> OpenAsync(string channel = "C1")
            {
                ChatConnection connection = await Rig.SlackAsync().ConfigureAwait(false);
                await Rig.OfficeAsync(connection, channel).ConfigureAwait(false);
                await Rig.LinkPersonAsync(connection, Rig.Fx.Admin, "U1").ConfigureAwait(false);
                return connection;
            }

            internal async Task<ConversationQuestionSet> AskAsync()
            {
                Turn turn = (await Rig.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).ConfigureAwait(false)).Single();
                AuthContext run = Rig.Fx.RunOf(Rig.Fx.Vp);
                run.ConversationId = turn.ConversationId;
                run.TurnId = turn.Id;
                ConversationQuestion question = new ConversationQuestion { Kind = ConversationQuestionKindEnum.SingleChoice, Question = "Which database?", Recommendation = 2 };
                question.Options.Add(new ConversationQuestionOption { Label = "SQLite" });
                question.Options.Add(new ConversationQuestionOption { Label = "PostgreSQL" });
                return await _Conversations.Questions.AskAsync(run, new List<ConversationQuestion?> { question }).ConfigureAwait(false);
            }

            // An executive without an owner talks to everybody in the tenant.
            internal async Task OpenToAllAsync()
            {
                Rig.Fx.Vp.OwnerUserId = null;
                await Rig.Db.Employees.UpdateAsync(Rig.Fx.Vp, null, null).ConfigureAwait(false);
            }

            internal async Task<ChatEvent> SayAsync(ChatConnection connection, ChatIncoming incoming)
            {
                await Rig.Intake.AcceptAsync(connection, incoming).ConfigureAwait(false);
                await Rig.Intake.ProcessAsync(connection).ConfigureAwait(false);
                return (await Rig.Db.ChatEvents.ReadMessageAsync(connection.Id, incoming.ChannelId, incoming.MessageId).ConfigureAwait(false))!;
            }

            // The answers of turns, once there are that many. A turn ends in the background; the catch-up takes one that ended
            // before its message was recorded, as the Admiral's loop does.
            internal async Task<List<ChatPost>> AnswersAsync(ChatConnection connection, int count)
            {
                List<ChatPost> posts = new List<ChatPost>();
                await AskTestHarness.WaitUntilAsync(async () =>
                {
                    await Answers.CatchUpAsync(DateTime.UtcNow.AddDays(-400)).ConfigureAwait(false);
                    posts = (await Rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Waiting, 100).ConfigureAwait(false)).Where(p => p.SourceKey!.StartsWith("turn:", StringComparison.Ordinal)).ToList();
                    return posts.Count >= count;
                }).ConfigureAwait(false);
                AssertTrue(posts.Count >= count, "expected " + count + " answers, got " + posts.Count);
                return posts;
            }

            internal async Task<List<ConversationMessage>> MessagesAsync(Conversation conversation)
            {
                return (await _Conversations.EnumerateMessagesAsync(Rig.Fx.Admin, conversation.Id, null).ConfigureAwait(false))!.Messages;
            }
        }
    }
}
