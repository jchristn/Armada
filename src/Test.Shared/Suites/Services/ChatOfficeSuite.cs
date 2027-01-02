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
    using Armada.Core.Services.Secrets;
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
                Case("answers_stay_where_asked", "A message written in Armada is answered in Armada only, and a failed turn says so in the thread without its reason", TestTags.Negative, AnswersAsync),
                Case("answered_once", "An answer that nobody saw is posted later, and only once", TestTags.Positive, CatchUpAsync),
                Case("files_and_empty_messages", "A message with files says that they were not read, and one without text starts no turn", TestTags.Negative, FilesAsync),
                Case("said_before_the_stop", "A message that was said before the Admiral stopped is not called lost", TestTags.Positive, SaidAsync),
                Case("a_wake_answers_in_its_thread", "A wake the executive asked for from a chat thread runs in its conversation, and its answer comes back to that thread without post_to_chat", TestTags.Positive, WakeInThreadAsync),
                Case("a_quiet_wake_is_silent_in_its_thread", "A wake the executive set for itself from a chat thread and ended Quiet posts nothing in the thread", TestTags.Negative, QuietWakeInThreadAsync),
                Case("an_order_answers_in_its_thread", "A standing order the executive sets from a chat thread remembers its conversation, its wakes run there, and each answer comes back to that thread", TestTags.Positive, OrderInThreadAsync)
            };
            foreach (ChatProviderEnum provider in new[] { ChatProviderEnum.Slack, ChatProviderEnum.Teams })
            {
                cases.Add(Case("Q1", "One question is posted without a position, and one reply sends it", TestTags.Positive, provider, OneQuestionAsync));
                cases.Add(Case("Q2", "Four questions, one of each kind, come one at a time with their position, and four answers go together and start one turn", TestTags.Positive, provider, FourQuestionsAsync));
                cases.Add(Case("Q3", "Back from question 3 changes answer 2, and answer 1 is still there", TestTags.Positive, provider, BackAsync));
                cases.Add(Case("Q4", "Dismiss on question 2 closes the set without an answer and starts no turn", TestTags.Positive, provider, DismissAsync));
                cases.Add(Case("Q5", "A set that is answered, dismissed or replaced by a message in Armada on question 2 is said so once in the thread, and a late reply is not sent", TestTags.Negative, provider, ClosedElsewhereAsync));
                cases.Add(Case("Q6", "After a restart on question 3 the thread gets the current question again, whether the cut-off reply was kept or not", TestTags.Reliability, provider, RestartAsync));
                cases.Add(Case("quick_replies", "Two quick replies answer two questions", TestTags.Positive, provider, QuickRepliesAsync));
            }

            cases.Add(Case("replies_read", "A reply is a choice only where it is nothing but valid option numbers", TestTags.Positive, ReadRepliesAsync));
            cases.Add(Case("stopped_on_the_last_answer", "A last reply that the stop cut off after it was sent is not asked again, and its answer comes to the thread", TestTags.Reliability, StoppedOnLastAsync));
            cases.Add(Case("replies_not_taken", "A reply that is too long or that no turn can take is refused with the reason, and its question still waits", TestTags.Negative, NotTakenAsync));
            cases.Add(Case("questions_in_direct_messages", "In direct messages the next message answers the question, and an edit of a reply says how to change it", TestTags.Positive, DirectQuestionsAsync));
            cases.Add(Case("replies_of_others", "Who may not write in the conversation answers none of its questions", TestTags.Negative, OthersReplyAsync));
            cases.Add(Case("asked_again", "When the answers bring new questions, the next reply in the thread answers the new set, and the old answers stay", TestTags.Positive, AskedAgainAsync));
            cases.Add(Case("reply_after_the_last", "A reply written right after the last answer is a message of its own and is not called late", TestTags.Positive, AfterTheLastAsync));
            cases.Add(Case("last_reply_races_armada", "When the last reply and an answer in Armada come at the same moment, one of them wins, one turn starts and the loser is told", TestTags.Reliability, RaceAsync));
            cases.Add(Case("stopped_then_closed_elsewhere", "A reply that the stop cut off is told that the questions were closed in Armada meanwhile, and no question is posted again", TestTags.Reliability, StoppedThenClosedAsync));
            cases.Add(Case("questions_nobody_saw", "A question that the service never took, or that was asked in Armada, does not catch a reply in the thread: it is an ordinary message that closes the set", TestTags.Negative, UnseenAsync));
            cases.Add(Case("deleted_while_open", "When the conversation is deleted on question 2, the thread is told once", TestTags.Negative, DeletedWhileOpenAsync));
            cases.Add(Case("replies_during_a_freeze", "A reply during a freeze is not kept, and after it the same question goes on", TestTags.Negative, FrozenReplyAsync));
            cases.Add(Case("secrets_in_kept_answers", "A secret of a run that is written in a reply is not stored with the kept answers", TestTags.Negative, KeptSecretAsync));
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

        private static async Task OneQuestionAsync(Office office, ChatProviderEnum provider)
        {
            ChatConnection connection = await AskedAsync(office, provider, Database());
            ChatPost card = (await office.QuestionsAsync(connection)).Single();
            AssertEqual("1", card.ThreadId);
            AssertEqual(office.Rig.Fx.Vp.Name, card.AuthorName);
            AssertEqual("Which database?\n\n1. SQLite\n2. PostgreSQL (recommended)\n\n" + ChatQuestions.Below(Database()), card.Text, "no position");
            AssertContains("back", ChatQuestions.Below(Database()));
            AssertContains("dismiss", ChatQuestions.Below(Database()));

            ChatEvent reply = await ReplyAsync(office, connection, "2", "2");
            await office.AnswersAsync(connection, 2);
            ConversationQuestionSet set = await office.SetAsync();
            AssertEqual(ConversationQuestionStateEnum.Answered, set.State);
            AssertEqual("2:", Said(set.Answers));
            AssertEqual(set.AnswerMessageId, reply.ConversationMessageId);
            AssertEqual(2, office.Runner.Calls.Count, "one turn");
            AssertContains("> Which database?\n\nPostgreSQL", office.Runner.Calls[1].Prompt);
            AssertEqual(1, (await office.QuestionsAsync(connection)).Count, "posted once");
            AssertEqual(0, (await office.NoticesAsync(connection)).Count, "it was closed here");
            await ReplyAsync(office, connection, "3", "Thanks");
            await office.AnswersAsync(connection, 3);
            AssertContains("Thanks", office.Runner.Calls[2].Prompt, "what follows is an ordinary message");
        }

        private static async Task FourQuestionsAsync(Office office, ChatProviderEnum provider)
        {
            ChatConnection connection = await AskedAsync(office, provider, Four());
            string[] replies = { "2", "3, 1", "1", "why do you ask?" };
            for (int i = 0; i < replies.Length; i++)
            {
                List<ChatPost> posts = await office.QuestionsAsync(connection);
                AssertEqual(i + 1, posts.Count, "one at a time");
                AssertContains("Question " + (i + 1) + " of 4: " + Four()[i].Question, posts[i].Text);
                AssertEqual("1", posts[i].ThreadId);
                AssertFalse(Enumerable.Range(1, 4).Any(n => n != i + 1 && posts[i].Text.Contains("Question " + n + " of", StringComparison.Ordinal)), "no other question");
                AssertContains(ChatQuestions.Below(Four()[i]), posts[i].Text);
                ConversationQuestionSet open = await office.SetAsync();
                AssertEqual(ConversationQuestionStateEnum.Open, open.State);
                AssertEqual(0, open.Answers.Count, "an open set shows no answer");
                AssertEqual(1, office.Runner.Calls.Count, "nothing is sent before the last");
                ChatEvent reply = await ReplyAsync(office, connection, "r" + i, replies[i]);
                AssertEqual(ChatEventStateEnum.Handled, reply.State);
            }

            await office.AnswersAsync(connection, 2);
            ConversationQuestionSet set = await office.SetAsync();
            AssertEqual(ConversationQuestionStateEnum.Answered, set.State);
            AssertEqual("2:|1,3:|1:|:why do you ask?", Said(set.Answers));
            AssertEqual(2, office.Runner.Calls.Count, "exactly one turn");
            AssertEqual(4, (await office.QuestionsAsync(connection)).Count);
            AssertEqual(1, (await office.MessagesAsync((await office.Rig.Db.Conversations.ReadByIdAsync(set.ConversationId))!)).Count(m => m.Role == ConversationMessageRoleEnum.User && m.ContentText.Contains("Which database?", StringComparison.Ordinal)), "one message with all answers");
        }

        private static async Task BackAsync(Office office, ChatProviderEnum provider)
        {
            ChatConnection connection = await AskedAsync(office, provider, Four());
            await ReplyAsync(office, connection, "r1", "back");
            AssertContains("Question 1 of 4", (await office.QuestionsAsync(connection))[1].Text, "nothing is before the first");
            await ReplyAsync(office, connection, "r2", "2");
            await ReplyAsync(office, connection, "r3", "1");
            AssertContains("Question 3 of 4", (await office.QuestionsAsync(connection)).Last().Text);
            await ReplyAsync(office, connection, "r4", " Back ");
            AssertContains("Question 2 of 4", (await office.QuestionsAsync(connection)).Last().Text);
            AssertEqual("2:", Said(await office.KeptAsync()), "answer 1 is still there");
            await ReplyAsync(office, connection, "r5", "2,3");
            AssertContains("Question 3 of 4", (await office.QuestionsAsync(connection)).Last().Text);
            await ReplyAsync(office, connection, "r6", "go back to the old one");
            await ReplyAsync(office, connection, "r7", "Friday");
            await office.AnswersAsync(connection, 2);
            AssertEqual("2:|2,3:|:go back to the old one|:Friday", Said((await office.SetAsync()).Answers));
            AssertEqual(2, office.Runner.Calls.Count);
        }

        private static async Task DismissAsync(Office office, ChatProviderEnum provider)
        {
            ChatConnection connection = await AskedAsync(office, provider, Four());
            await ReplyAsync(office, connection, "r1", "2");
            ChatEvent reply = await ReplyAsync(office, connection, "r2", "Dismiss");
            AssertEqual(ChatEventStateEnum.Handled, reply.State);
            AssertNull(reply.ConversationMessageId, "nothing is said to the executive");
            ConversationQuestionSet set = await office.SetAsync();
            AssertEqual(ConversationQuestionStateEnum.Dismissed, set.State);
            AssertEqual(0, set.Answers.Count);
            AssertNull(set.AnswerMessageId);
            AssertEqual(ChatQuestions.DismissedHere, (await office.NoticesAsync(connection)).Single().Text);
            AssertEqual(2, (await office.QuestionsAsync(connection)).Count, "no other question follows");
            AssertEqual(1, office.Runner.Calls.Count, "no turn");
            await ReplyAsync(office, connection, "r3", "Do it your way");
            await office.AnswersAsync(connection, 2);
            AssertContains("Do it your way", office.Runner.Calls[1].Prompt, "the thread goes on");
        }

        private static async Task ClosedElsewhereAsync(Office office, ChatProviderEnum provider)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenOnAsync(provider);
            QuestionAnswerService inArmada = new QuestionAnswerService(rig.Db, office.Conversations, office.Turns);
            AuthContext person = AuthorityFixture.AsPerson(rig.Fx.Admin);
            foreach (string way in new[] { "answered", "dismissed", "message" })
            {
                await office.AskInThreadAsync(connection, way, Four());
                ConversationQuestionSet set = await office.SetAsync();
                await ReplyAsync(office, connection, way + "1", "2", way);
                int calls = office.Runner.Calls.Count;
                int ended = office.Ended;
                if (way == "answered")
                {
                    await inArmada.AnswerAsync(person, set.ConversationId, set.Id, new ConversationQuestionAnswerRequest { Answers = Enumerable.Range(1, 4).Select(n => new ConversationQuestionAnswer { Question = n, Text = "in Armada" }).ToList() });
                }
                else if (way == "dismissed") await inArmada.DismissAsync(person, set.ConversationId, set.Id);
                else AssertEqual(202, (await office.Turns.SendMessageAsync(person, set.ConversationId, new ConversationMessageSendRequest { Content = "Wait until Monday" })).StatusCode);

                int turns = way == "dismissed" ? 0 : 1;
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(office.Ended == ended + turns)), way);
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await office.NoticesAsync(connection, way)).Count == 1), way + " is said in the thread");
                string line = (await office.NoticesAsync(connection, way)).Single().Text;
                AssertContains(way == "message" ? "closed by a message written in Armada" : way + " in Armada", line);
                if (way == "message")
                {
                    string prompt = office.Runner.Calls.Last().Prompt;
                    AssertContains("Question 1: Which database?\nAnswer: PostgreSQL", prompt, "the note holds the answer given so far");
                    AssertContains("Question 2 of 4", prompt);
                }

                ChatEvent late = await ReplyAsync(office, connection, way + "2", "2", way);
                AssertEqual(ChatEventStateEnum.Refused, late.State, way);
                AssertNull(late.ConversationMessageId, way);
                AssertEqual(1, (await office.NoticesAsync(connection, way)).Count, "one line");
                AssertEqual(calls + turns, office.Runner.Calls.Count, "a late reply is not sent: " + way);
                AssertEqual(way == "answered" ? ":in Armada|:in Armada|:in Armada|:in Armada" : "", Said((await rig.Db.ConversationQuestions.ReadAsync(set.TenantId, set.Id))!.Answers), "nothing of the thread's: " + way);
                AssertEqual(2, (await office.QuestionsAsync(connection)).Count(p => p.SourceKey!.Contains(set.Id, StringComparison.Ordinal)), "no other question follows");

                // Once the line stands in the thread, what is written below it is a message of its own.
                await office.DeliverAsync(connection);
                rig.Time.Advance(TimeSpan.FromSeconds(1));
                ChatEvent after = await ReplyAsync(office, connection, way + "3", "Something new", way);
                AssertEqual(ChatEventStateEnum.Handled, after.State);
                AssertNotNull(after.ConversationMessageId, way);
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(office.Ended == ended + turns + 1)), "its turn ends");
            }
        }

        private static async Task RestartAsync(Office office, ChatProviderEnum provider)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenOnAsync(provider);
            foreach (string cut in new[] { "before", "kept", "posted" })
            {
                await office.AskInThreadAsync(connection, cut, Four());
                ConversationQuestionSet set = await office.SetAsync();
                await ReplyAsync(office, connection, cut + "1", "2", cut);
                if (cut == "before") await ReplyAsync(office, connection, cut + "2", "1", cut);

                // The Admiral stops while it handles the reply: before the answer is kept, after it, or after the next question too.
                string last = cut == "before" ? "3" : "2";
                ChatEvent stopped = (await rig.Intake.AcceptAsync(connection, ChatRig.Says(cut + last, "1", channel: office.Channel, thread: cut)))!;
                AssertTrue(await rig.Db.ChatEvents.ClaimAsync(stopped.Id));
                if (cut != "before") AssertTrue(await rig.Db.ConversationQuestions.TryKeepAnswersAsync(set.TenantId, set.Id, (await office.KeptAsync()).Append(new ConversationQuestionAnswer { Question = 2, Choices = new List<int> { 1 } }).ToList()));
                if (cut == "posted") await office.Answers.Questions.PostAsync(set, (await rig.Db.ChatThreads.EnumerateByConversationAsync(set.ConversationId)).Single(), 3, stopped.Id);

                int calls = office.Runner.Calls.Count;
                Office restarted = new Office(new ChatRig(rig.Fx), office);
                AssertEqual(1, await restarted.Rig.Intake.RecoverAsync(connection));
                List<ChatPost> posts = (await office.QuestionsAsync(connection)).Where(p => p.SourceKey!.Contains(set.Id, StringComparison.Ordinal)).ToList();
                AssertEqual(cut == "before" ? 4 : 3, posts.Count, cut);
                AssertContains("Question 3 of 4", posts.Last().Text, cut);
                AssertEqual("2:|1:", Said(await office.KeptAsync()), "nothing that was kept is lost");
                AssertFalse((await rig.PostsAsync(connection)).Contains("Armada stopped", StringComparison.Ordinal), "in place of the general note");
                AssertEqual(ConversationQuestionStateEnum.Open, (await office.SetAsync()).State);
                AssertEqual(0, await restarted.Rig.Intake.RecoverAsync(connection), "once");

                await ReplyAsync(restarted, connection, cut + "8", "2", cut);
                await ReplyAsync(restarted, connection, cut + "9", "Friday", cut);
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(restarted.Ended == 1)), "the turn ends");
                AssertEqual("2:|1:|2:|:Friday", Said((await office.SetAsync()).Answers), cut);
                AssertEqual(calls, office.Runner.Calls.Count);
                AssertEqual(1, restarted.Runner.Calls.Count, "one turn");
            }
        }

        private static async Task QuickRepliesAsync(Office office, ChatProviderEnum provider)
        {
            ChatConnection connection = await AskedAsync(office, provider, Four());
            await office.Rig.Intake.AcceptAsync(connection, ChatRig.Says("r1", "1", channel: office.Channel, thread: "1"));
            office.Rig.Time.Advance(TimeSpan.FromSeconds(1));
            await office.Rig.Intake.AcceptAsync(connection, ChatRig.Says("r2", "2", channel: office.Channel, thread: "1"));
            AssertEqual(2, await office.Rig.Intake.ProcessAsync(connection));
            AssertEqual("1:|2:", Said(await office.KeptAsync()));
            List<ChatPost> posts = await office.QuestionsAsync(connection);
            AssertEqual(3, posts.Count);
            AssertContains("Question 3 of 4", posts.Last().Text);
            AssertEqual(1, office.Runner.Calls.Count);
        }

        private static Task ReadRepliesAsync(Office office)
        {
            ConversationQuestion multi = Four()[1];
            foreach (string[] line in new[]
            {
                new[] { "0", "1", "1:" }, new[] { "0", "3", ":3" }, new[] { "0", "0", ":0" }, new[] { "0", "1,2", ":1,2" }, new[] { "0", "-1", ":-1" }, new[] { "0", "+1", ":+1" }, new[] { "0", "1.", ":1." }, new[] { "0", "99999999999", ":99999999999" }, new[] { "0", "PostgreSQL", ":PostgreSQL" },
                new[] { "1", "2", "2:" }, new[] { "1", "3,1", "1,3:" }, new[] { "1", "1 , 2", "1,2:" }, new[] { "1", "2,2", "2:" }, new[] { "1", "1,9", ":1,9" }, new[] { "1", "1,", ":1," }, new[] { "1", "1 2", ":1 2" }, new[] { "1", "1, maybe", ":1, maybe" },
                new[] { "2", "2", "2:" }, new[] { "2", "yes", ":yes" }, new[] { "3", "1", ":1" }
            })
            {
                int at = Int32.Parse(line[0], System.Globalization.CultureInfo.InvariantCulture);
                ConversationQuestionAnswer read = ChatQuestions.Read(Four()[at], at + 1, line[1], line[1]);
                AssertEqual(line[2], Said(new List<ConversationQuestionAnswer> { read }), Four()[at].Kind + " " + line[1]);
                AssertEqual(at + 1, read.Question);
            }

            AssertContains("commas", ChatQuestions.Below(multi));
            AssertFalse(ChatQuestions.Below(Four()[3]).Contains("number", StringComparison.Ordinal), "an open question has no option");
            return Task.CompletedTask;
        }

        private static async Task StoppedOnLastAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Database());
            ConversationQuestionSet set = await office.SetAsync();
            ChatEvent stopped = (await rig.Intake.AcceptAsync(connection, ChatRig.Says("2", "2", thread: "1")))!;
            AssertTrue(await rig.Db.ChatEvents.ClaimAsync(stopped.Id));
            office.Runner.Reply = "PostgreSQL it is.";
            office.Answers.Questions.Closing(set.Id);
            await new QuestionAnswerService(rig.Db, office.Conversations, office.Turns).AnswerAsync(AuthorityFixture.AsPerson(rig.Fx.Admin), set.ConversationId, set.Id, new ConversationQuestionAnswerRequest { Answers = new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 2 } } } });
            AssertEqual(1, await rig.Intake.RecoverAsync(connection));
            ChatEvent settled = (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "2"))!;
            AssertEqual(ChatEventStateEnum.Handled, settled.State);
            AssertEqual((await office.SetAsync()).AnswerMessageId, settled.ConversationMessageId);
            AssertEqual("PostgreSQL it is.", (await office.AnswersAsync(connection, 2)).Last().Text);
            AssertEqual(1, (await office.QuestionsAsync(connection)).Count);
            AssertEqual(0, (await office.NoticesAsync(connection)).Count);
            AssertEqual(2, office.Runner.Calls.Count);
        }

        private static async Task NotTakenAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Four());
            ChatEvent tooLong = await ReplyAsync(office, connection, "r1", new string('x', ConversationQuestionAnswer.MaxTextLength + 1));
            AssertEqual(ChatEventStateEnum.Refused, tooLong.State);
            AssertContains("longer than 4000 characters", await rig.PostsAsync(connection));
            AssertEqual(0, (await office.KeptAsync()).Count);

            rig.Fx.Vp.Status = EmployeeStatusEnum.Retired;
            await rig.Db.Employees.UpdateAsync(rig.Fx.Vp, null, null);
            ChatEvent refused = await ReplyAsync(office, connection, "r2", "2");
            AssertEqual(ChatEventStateEnum.Refused, refused.State);
            AssertEqual(0, (await office.KeptAsync()).Count);
            AssertEqual(ConversationQuestionStateEnum.Open, (await office.SetAsync()).State);
            rig.Fx.Vp.Status = EmployeeStatusEnum.Active;
            await rig.Db.Employees.UpdateAsync(rig.Fx.Vp, null, null);

            ChatIncoming withFile = ChatRig.Says("r3", "2", thread: "1");
            withFile.HasFiles = true;
            await office.SayAsync(connection, withFile);
            AssertEqual("2:", Said(await office.KeptAsync()), "a file changes no choice");
            AssertEqual(1, office.Runner.Calls.Count);
        }

        private static async Task DirectQuestionsAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync(ChatLink.Direct);
            await office.OpenToAllAsync();
            office.Asks = Four();
            await office.SayAsync(connection, Direct("1", "Set up the database", "U1"));
            await office.AnswersAsync(connection, 1);
            ChatEvent reply = await office.SayAsync(connection, Direct("2", "2", "U1"));
            List<ChatPost> posts = await office.QuestionsAsync(connection);
            AssertContains("Question 2 of 4", posts.Last().Text);
            AssertNull(posts.Last().ThreadId, "direct messages have no thread");
            AssertEqual("2:", Said(await office.KeptAsync()));
            AssertEqual(ChatEventStateEnum.Handled, reply.State);

            ChatIncoming edit = Direct("2", "1", "U1");
            edit.Kind = ChatEventKindEnum.Edited;
            await rig.Intake.AcceptAsync(connection, edit);
            await rig.Intake.AcceptAsync(connection, edit);
            AssertEqual("2:", Said(await office.KeptAsync()), "Armada keeps the first text");
            AssertEqual(1, (await rig.PostsAsync(connection)).Split('|').Count(t => t == ChatQuestions.EditedReply));
        }

        private static async Task OthersReplyAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Four());
            await office.OpenToAllAsync();
            await rig.LinkPersonAsync(connection, rig.Fx.Employees.UserA, "U2");
            foreach (string text in new[] { "2", "dismiss", "back" })
            {
                ChatEvent other = await office.SayAsync(connection, ChatRig.Says("o" + text, text, "U2", thread: "1"));
                AssertEqual(ChatEventStateEnum.Refused, other.State, text);
            }

            ChatEvent stranger = await office.SayAsync(connection, ChatRig.Says("s", "2", "U9", thread: "1"));
            AssertEqual(ChatEventStateEnum.Refused, stranger.State);
            AssertEqual(ConversationQuestionStateEnum.Open, (await office.SetAsync()).State);
            AssertEqual(0, (await office.KeptAsync()).Count);
            AssertEqual(1, (await office.QuestionsAsync(connection)).Count);
            AssertEqual(1, office.Runner.Calls.Count);
        }

        private static async Task AskedAgainAsync(Office office)
        {
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Database());
            ConversationQuestionSet first = await office.SetAsync();
            office.Asks = Four();
            await ReplyAsync(office, connection, "2", "2");
            await office.AnswersAsync(connection, 2);
            ConversationQuestionSet second = await office.SetAsync();
            AssertNotEqual(first.Id, second.Id, "the second turn asked");
            AssertContains("Question 1 of 4", (await office.QuestionsAsync(connection)).Last().Text);
            await ReplyAsync(office, connection, "3", "1");
            AssertEqual("1:", Said(await office.KeptAsync()), "the reply answers the new set");
            AssertContains("Question 2 of 4", (await office.QuestionsAsync(connection)).Last().Text);
            AssertEqual("2:", Said((await office.Rig.Db.ConversationQuestions.ReadAsync(first.TenantId, first.Id))!.Answers), "the old one is as it was");
            AssertEqual(0, (await office.NoticesAsync(connection)).Count);
            AssertEqual(2, office.Runner.Calls.Count);
        }

        private static async Task AfterTheLastAsync(Office office)
        {
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Database());
            await office.Rig.Intake.AcceptAsync(connection, ChatRig.Says("2", "1", thread: "1"));
            office.Rig.Time.Advance(TimeSpan.FromSeconds(1));
            await office.Rig.Intake.AcceptAsync(connection, ChatRig.Says("3", "And tell the team", thread: "1"));
            AssertEqual(2, await office.Rig.Intake.ProcessAsync(connection));
            ChatEvent after = (await office.Rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "3"))!;
            AssertEqual(ChatEventStateEnum.Handled, after.State);
            AssertNotNull(after.ConversationMessageId);
            AssertNotEqual((await office.SetAsync()).AnswerMessageId, after.ConversationMessageId);
            AssertEqual("1:", Said((await office.SetAsync()).Answers));
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(office.Runner.Calls.Any(c => c.Prompt.Contains("And tell the team", StringComparison.Ordinal)))), "the executive reads it");
            AssertEqual(0, (await office.NoticesAsync(connection)).Count);
        }

        private static async Task RaceAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await office.OpenAsync();
            QuestionAnswerService inArmada = new QuestionAnswerService(rig.Db, office.Conversations, office.Turns);
            for (int round = 0; round < 6; round++)
            {
                string thread = "race" + round;
                bool chatFirst = round % 2 == 1;
                await office.AskInThreadAsync(connection, thread, new[] { Database() });
                ConversationQuestionSet set = await office.SetAsync();
                int calls = office.Runner.Calls.Count;
                int ended = office.Ended;
                Task<bool> elsewhere = Task.Run(async () =>
                {
                    // Every other time the reply gets a head start: Armada answers only once the set was closed in the thread.
                    if (chatFirst) AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ConversationQuestions.ReadAsync(set.TenantId, set.Id))!.State != ConversationQuestionStateEnum.Open), "the reply closes the set");
                    try
                    {
                        await inArmada.AnswerAsync(AuthorityFixture.AsPerson(rig.Fx.Admin), set.ConversationId, set.Id, new ConversationQuestionAnswerRequest { Answers = new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = 1, Text = "in Armada" } } });
                        return true;
                    }
                    catch (ConversationQuestionRefusedException)
                    {
                        return false;
                    }
                });
                ChatEvent reply = await ReplyAsync(office, connection, thread + "r", "2", thread);
                bool armadaWon = await elsewhere;
                AssertFalse(chatFirst && armadaWon, "a set that the thread closed takes no answer");
                ConversationQuestionSet closed = await office.SetAsync();
                AssertEqual(ConversationQuestionStateEnum.Answered, closed.State);
                AssertEqual(armadaWon ? ":in Armada" : "2:", Said(closed.Answers), "the answers of the winner");
                AssertEqual(armadaWon ? ChatEventStateEnum.Refused : ChatEventStateEnum.Handled, reply.State);
                AssertEqual(armadaWon ? null : closed.AnswerMessageId, reply.ConversationMessageId);
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => office.Ended == ended + 1 && (await office.NoticesAsync(connection, thread)).Count == (armadaWon ? 1 : 0)), "one turn, and a line only for the loser in the thread");
                AssertEqual(calls + 1, office.Runner.Calls.Count, "one turn");
            }
        }

        private static async Task StoppedThenClosedAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Four());
            ConversationQuestionSet set = await office.SetAsync();
            await ReplyAsync(office, connection, "r1", "2");
            ChatEvent stopped = (await rig.Intake.AcceptAsync(connection, ChatRig.Says("r2", "1", thread: "1")))!;
            AssertTrue(await rig.Db.ChatEvents.ClaimAsync(stopped.Id));
            await new QuestionAnswerService(rig.Db, office.Conversations, office.Turns).DismissAsync(AuthorityFixture.AsPerson(rig.Fx.Admin), set.ConversationId, set.Id);
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await office.NoticesAsync(connection)).Count == 1), "told when it was closed");

            Office restarted = new Office(new ChatRig(rig.Fx), office);
            AssertEqual(1, await restarted.Rig.Intake.RecoverAsync(connection));
            AssertContains("dismissed in Armada", (await office.NoticesAsync(connection)).Single().Text, "and not a second time");
            AssertEqual(2, (await office.QuestionsAsync(connection)).Count, "a closed set asks nothing");
            AssertEqual(ChatEventStateEnum.Refused, (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "r2"))!.State);
            AssertFalse((await rig.PostsAsync(connection)).Contains("Armada stopped", StringComparison.Ordinal), "in place of the general note");
            AssertEqual(1, office.Runner.Calls.Count + restarted.Runner.Calls.Count, "nothing was sent");
        }

        private static async Task UnseenAsync(Office office)
        {
            ChatRig rig = office.Rig;
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Four());
            ChatPost lost = (await office.QuestionsAsync(connection)).Single();
            lost.State = ChatPostStateEnum.Undelivered;
            await rig.Db.ChatPosts.UpdateAsync(lost);
            ChatEvent reply = await ReplyAsync(office, connection, "2", "Use the old server");
            AssertNotNull(reply.ConversationMessageId, "an ordinary message");
            ConversationQuestionSet undelivered = await office.SetAsync();
            AssertEqual(ConversationQuestionStateEnum.Superseded, undelivered.State);
            AssertEqual(reply.ConversationMessageId, undelivered.AnswerMessageId);
            await office.AnswersAsync(connection, 2);

            // The same conversation, and a turn that somebody started in Armada.
            office.Asks = Four();
            int ended = office.Ended;
            AssertEqual(202, (await office.Turns.SendMessageAsync(AuthorityFixture.AsPerson(rig.Fx.Admin), undelivered.ConversationId, new ConversationMessageSendRequest { Content = "Plan it" })).StatusCode);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(office.Ended > ended)), "the asking turn ends");
            ConversationQuestionSet inArmada = await office.SetAsync();
            AssertNotEqual(undelivered.Id, inArmada.Id);
            AssertEqual(ConversationQuestionStateEnum.Open, inArmada.State);
            AssertEqual(0, (await office.QuestionsAsync(connection)).Count, "what is asked in Armada is not posted");
            ChatEvent second = await ReplyAsync(office, connection, "3", "2");
            AssertNotNull(second.ConversationMessageId, "an ordinary message");
            AssertEqual(ConversationQuestionStateEnum.Superseded, (await office.SetAsync()).State);
            AssertEqual(0, (await office.QuestionsAsync(connection)).Count);
            AssertEqual(0, (await office.NoticesAsync(connection)).Count, "a thread that showed nothing is told nothing");
        }

        private static async Task DeletedWhileOpenAsync(Office office)
        {
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Four());
            ConversationQuestionSet set = await office.SetAsync();
            await ReplyAsync(office, connection, "r1", "2");
            AssertTrue(await office.Conversations.DeleteConversationAsync(AuthorityFixture.AsPerson(office.Rig.Fx.Admin), set.ConversationId));
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await office.NoticesAsync(connection)).Count == 1), "the thread is told");
            AssertContains("their conversation was deleted", (await office.NoticesAsync(connection)).Single().Text);
            AssertEqual(2, (await office.QuestionsAsync(connection)).Count, "no other question follows");
            AssertEqual(1, office.Runner.Calls.Count, "no turn");
        }

        private static async Task FrozenReplyAsync(Office office)
        {
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Four());
            office.Rig.Freezes.Hold = new FreezeHold { FreezeId = "frz_1" };
            foreach (string text in new[] { "2", "dismiss" }) AssertEqual(ChatEventStateEnum.Refused, (await ReplyAsync(office, connection, "f" + text, text)).State, text);
            AssertEqual(ConversationQuestionStateEnum.Open, (await office.SetAsync()).State);
            AssertEqual(0, (await office.KeptAsync()).Count);
            office.Rig.Freezes.Hold = null;
            await ReplyAsync(office, connection, "r1", "1");
            AssertEqual("1:", Said(await office.KeptAsync()), "question 1 still waited");
            AssertContains("Question 2 of 4", (await office.QuestionsAsync(connection)).Last().Text);
        }

        private static async Task KeptSecretAsync(Office office)
        {
            string secret = "kept-" + Guid.NewGuid().ToString("N");
            string run = "trn_" + secret;
            ChatConnection connection = await AskedAsync(office, ChatProviderEnum.Slack, Four());
            await ReplyAsync(office, connection, "r1", "use " + secret);
            AssertContains(secret, Said(await office.KeptAsync()), "without a registered secret the words are kept as written");
            await ReplyAsync(office, connection, "r2", "back");
            DeliveredSecrets.Register(run, secret);
            try
            {
                await ReplyAsync(office, connection, "r3", "use " + secret + " now");
                string kept = Said(await office.KeptAsync());
                AssertFalse(kept.Contains(secret, StringComparison.Ordinal), "the secret is not stored");
                AssertContains(" now", kept, "the rest of the answer is");
                AssertContains("Question 2 of 4", (await office.QuestionsAsync(connection)).Last().Text);
            }
            finally
            {
                DeliveredSecrets.EndRun(run, DateTime.UtcNow - DeliveredSecrets.KeptAfterRun - TimeSpan.FromMinutes(1));
            }
        }

        // A thread "1" in which the executive asked.
        private static async Task<ChatConnection> AskedAsync(Office office, ChatProviderEnum provider, params ConversationQuestion[] questions)
        {
            ChatConnection connection = await office.OpenOnAsync(provider);
            await office.AskInThreadAsync(connection, "1", questions);
            return connection;
        }

        private static Task<ChatEvent> ReplyAsync(Office office, ChatConnection connection, string id, string text, string thread = "1")
        {
            return office.SayAsync(connection, ChatRig.Says(id, text, channel: office.Channel, thread: thread));
        }

        private static string Said(List<ConversationQuestionAnswer> answers)
        {
            return String.Join("|", answers.Select(a => String.Join(",", a.Choices) + ":" + a.Text));
        }

        private static ConversationQuestion Database()
        {
            return new ConversationQuestion { Kind = ConversationQuestionKindEnum.SingleChoice, Question = "Which database?", Recommendation = 2, Options = Options("SQLite", "PostgreSQL") };
        }

        private static ConversationQuestion[] Four()
        {
            return new[]
            {
                Database(),
                new ConversationQuestion { Kind = ConversationQuestionKindEnum.MultiChoice, Question = "Which backups?", Options = Options("Hourly", "Daily", "Weekly") },
                new ConversationQuestion { Kind = ConversationQuestionKindEnum.YesNo, Question = "Delete the old one?" },
                new ConversationQuestion { Kind = ConversationQuestionKindEnum.OpenText, Question = "When?" }
            };
        }

        private static List<ConversationQuestionOption> Options(params string[] labels)
        {
            return labels.Select(label => new ConversationQuestionOption { Label = label }).ToList();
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

        private static TestCaseDescriptor Case(string id, string name, string tag, ChatProviderEnum provider, Func<Office, ChatProviderEnum, Task> body)
        {
            return Case(id + "_" + provider.ToString().ToLowerInvariant(), id + " as " + provider + ": " + name, tag, office => body(office, provider));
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
            private string? _SetId;

            // The services of another Admiral over the same database, in the channel of the one before it.
            internal Office(ChatRig rig, Office before) : this(rig)
            {
                Channel = before.Channel;
                rig.Time.Advance(before.Rig.Time.GetUtcNow() - rig.Time.GetUtcNow() + TimeSpan.FromSeconds(1));
            }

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
                _Conversations.Questions.OnClosed += set => _ = Task.Run(() => Answers.Questions.OnClosedAsync(set));
                rig.Intake.Questions = Answers.Questions;
                Runner.BeforeGate = _ => AskAsync().GetAwaiter().GetResult();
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

            internal ConversationService Conversations => _Conversations;

            internal string Channel { get; private set; } = "C1";

            // What the next turn asks with ask_user, or null.
            internal ConversationQuestion[]? Asks { get; set; } = null;

            internal async Task<ChatConnection> OpenOnAsync(ChatProviderEnum provider)
            {
                if (provider == ChatProviderEnum.Slack) return await OpenAsync().ConfigureAwait(false);
                Channel = "19:a@thread.tacv2";
                ChatConnection connection = await Rig.TeamsAsync().ConfigureAwait(false);
                await Rig.OfficeAsync(connection, Channel).ConfigureAwait(false);
                await Rig.LinkPersonAsync(connection, Rig.Fx.Admin, "U1").ConfigureAwait(false);
                return connection;
            }

            internal async Task AskInThreadAsync(ChatConnection connection, string thread, ConversationQuestion[] questions)
            {
                Asks = questions;
                int ended = Ended;
                await SayAsync(connection, ChatRig.Says(thread, "Set up the database", channel: Channel)).ConfigureAwait(false);
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(Ended > ended)).ConfigureAwait(false), "the asking turn ends");
                await Answers.CatchUpAsync(DateTime.UtcNow.AddDays(-400)).ConfigureAwait(false);
            }

            private async Task AskAsync()
            {
                if (Asks == null) return;
                Turn turn = (await Rig.Db.Turns.EnumerateByStateAsync(TurnStateEnum.Running, 10).ConfigureAwait(false)).Single();
                AuthContext run = Rig.Fx.RunOf(Rig.Fx.Vp);
                run.ConversationId = turn.ConversationId;
                run.TurnId = turn.Id;
                _SetId = (await _Conversations.Questions.AskAsync(run, Asks).ConfigureAwait(false)).Id;
                Asks = null;
            }

            // The set that was asked last.
            internal async Task<ConversationQuestionSet> SetAsync()
            {
                return (await Rig.Db.ConversationQuestions.ReadAsync(EmployeeFixture.TenantA, _SetId!).ConfigureAwait(false))!;
            }

            internal Task<List<ConversationQuestionAnswer>> KeptAsync()
            {
                return Rig.Db.ConversationQuestions.ReadKeptAnswersAsync(EmployeeFixture.TenantA, _SetId!);
            }

            internal Task<List<ChatPost>> QuestionsAsync(ChatConnection connection)
            {
                return PostsAsync(connection, "question:");
            }

            // What the threads, or one of them, were told about questions that closed.
            internal async Task<List<ChatPost>> NoticesAsync(ChatConnection connection, string? thread = null)
            {
                return (await PostsAsync(connection, "question-").ConfigureAwait(false)).Where(p => thread == null || p.ThreadId == thread).ToList();
            }

            private async Task<List<ChatPost>> PostsAsync(ChatConnection connection, string key)
            {
                List<ChatPost> posts = await Rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Waiting, 100).ConfigureAwait(false);
                posts.AddRange(await Rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Sent, 100).ConfigureAwait(false));
                return posts.Where(p => p.SourceKey!.StartsWith(key, StringComparison.Ordinal)).OrderBy(p => p.CreatedUtc).ToList();
            }

            // The service takes everything that waits.
            internal async Task DeliverAsync(ChatConnection connection)
            {
                foreach (ChatPost post in await Rig.Db.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Waiting, 100).ConfigureAwait(false))
                {
                    post.State = ChatPostStateEnum.Sent;
                    post.SentUtc = Rig.Time.GetUtcNow().UtcDateTime;
                    await Rig.Db.ChatPosts.UpdateAsync(post).ConfigureAwait(false);
                }
            }

            // An executive without an owner talks to everybody in the tenant.
            internal async Task OpenToAllAsync()
            {
                Rig.Fx.Vp.OwnerUserId = null;
                await Rig.Db.Employees.UpdateAsync(Rig.Fx.Vp, null, null).ConfigureAwait(false);
            }

            internal async Task<ChatEvent> SayAsync(ChatConnection connection, ChatIncoming incoming)
            {
                // So that the posts of each message have a time of their own, as they have in a chat.
                Rig.Time.Advance(TimeSpan.FromSeconds(1));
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
