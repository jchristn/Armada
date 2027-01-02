namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Secrets;
    using Armada.Server.Ask;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The edges of the questions of a conversation: arguments as a captain writes them, races between the ways a set closes,
    /// shared conversations, conversations that take no turn, half-stored sets, and granted secrets.
    /// </summary>
    public sealed class ConversationQuestionsEdgeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ConversationQuestionsEdges";
        private const string Good = "{\"questions\":[{\"question\":\"Which database?\",\"kind\":\"SingleChoice\",\"options\":[{\"label\":\"SQLite\"},{\"label\":\"PostgreSQL\"}]}]}";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Questions in a conversation: edges", new List<TestCaseDescriptor>
            {
                Case("tool_arguments", "Omitted, null, empty and blank arguments of ask_user are read as absent, and explicit ones are kept", TestTags.Positive, ArgumentsAsync),
                Case("tool_refusals", "Wrong arguments of ask_user are refused with the reason, and nothing is stored", TestTags.Negative, RefusalsAsync),
                Case("no_approval", "An executive that holds no authority asks without a proposal, where another tool that acts waits for approval", TestTags.Positive, NoApprovalAsync),
                Case("typed_during_the_turn", "A message typed while the asking turn still runs closes the set, and the next turn is told what was asked", TestTags.Positive, TypedDuringTurnAsync),
                Case("ways_to_close_race", "An answer, a dismissal and a typed message at once close the set once, and the turns match what won", TestTags.Reliability, RaceAsync),
                Case("no_turn_possible", "While the captain is off or the executive is retired an answer is refused and the set still waits", TestTags.Negative, NoTurnAsync),
                Case("shared_conversation", "A member of the office answers in a shared conversation under their own name, and loses it when it is no longer shared", TestTags.Positive, SharedAsync),
                Case("cancelled_ask", "An ask that is cancelled leaves no set that would block the next one", TestTags.Negative, CancelledAsync),
                Case("never_shown", "A start removes an open set without its message, and keeps the one that is shown", TestTags.Reliability, NeverShownAsync),
                Case("secrets", "The value of a granted secret is in no stored question, answer, message or prompt", TestTags.Negative, SecretsAsync),
                Case("many_lines", "Every line of a question of several lines is quoted in the answer", TestTags.Positive, LinesAsync),
                Case("client_gone_while_typing", "A client that hangs up while its message is stored leaves no set open beyond that message, and no words are lost", TestTags.Reliability, ClientGoneAsync),
                Case("message_of_a_run", "A message that an employee sends into the conversation is no reply of the person, and the set still waits", TestTags.Negative, RunMessageAsync),
                Case("lost_message_then_dismissed", "A dismissal after a typed message that never arrived names no message, and a closed set takes no reply", TestTags.Negative, LostThenDismissedAsync),
                Case("member_stopped_while_typing", "The typed reply of a member that a stop cut off closes the set under the member's name, for everyone in the office", TestTags.Reliability, MemberStoppedAsync),
                Case("kept_answers", "Answers kept on an open set are read back in order and shown by no other read, and a closed set takes none", TestTags.Positive, KeptAsync),
                Case("kept_answers_dropped", "A set that is dismissed or replied to drops the kept answers, and an answer replaces them", TestTags.Negative, KeptDroppedAsync),
                Case("kept_answers_in_the_note", "A message typed in Armada tells its turn the answers given before, and the note still fits when they are long", TestTags.Positive, KeptNoteAsync)
            });
        }

        private static async Task ArgumentsAsync(AskTestHarness h)
        {
            RegisterTool(h);
            AuthContext owner = Person(Constants.DefaultUserId);
            foreach (string absent in new[] { "", ",\"header\":null,\"options\":null,\"recommendation\":null", ",\"header\":\"\",\"options\":[]", ",\"header\":\" \\t \"" })
            {
                ConversationQuestion open = (await AskedAsync(h, owner, "{\"questions\":[{\"question\":\"Why?\",\"kind\":\"OpenText\"" + absent + "}]}").ConfigureAwait(false)).Questions.Single();
                AssertNull(open.Header, absent);
                AssertEqual(0, open.Options.Count, absent);
                AssertNull(open.Recommendation, absent);
            }

            foreach (string absent in new[] { "", ",\"detail\":null", ",\"detail\":\"\"", ",\"detail\":\"  \"" })
            {
                ConversationQuestion choice = (await AskedAsync(h, owner, "{\"questions\":[{\"question\":\"Which?\",\"kind\":\"MultiChoice\",\"options\":[{\"label\":\"a\"" + absent + "},{\"label\":\"b\",\"detail\":\"why b\"}],\"recommendation\":2,\"header\":\"Pick\"}]}").ConfigureAwait(false)).Questions.Single();
                AssertNull(choice.Options[0].Detail, absent);
                AssertEqual("why b", choice.Options[1].Detail, "explicit");
                AssertEqual(2, choice.Recommendation, "explicit");
                AssertEqual("Pick", choice.Header, "explicit");
                AssertEqual(ConversationQuestionKindEnum.MultiChoice, choice.Kind);
            }
        }

        private static async Task RefusalsAsync(AskTestHarness h)
        {
            RegisterTool(h);
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            Dictionary<string, string> wrong = new Dictionary<string, string>
            {
                ["{}"] = "1 to 4",
                ["{\"questions\":null}"] = "1 to 4",
                ["{\"questions\":[]}"] = "1 to 4",
                ["{\"questions\":[null]}"] = "Question 1 is empty",
                ["{\"questions\":[{}]}"] = "no question text",
                ["{\"questions\":[{\"question\":null,\"kind\":\"OpenText\"}]}"] = "no question text",
                ["{\"questions\":[{\"question\":\"  \",\"kind\":\"OpenText\"}]}"] = "no question text",
                ["{\"questions\":[{\"question\":\"Which?\"}]}"] = "needs 2 to 6 options",
                ["{\"questions\":[{\"question\":\"Which?\",\"kind\":\"Slider\"}]}"] = "could not be read",
                ["{\"questions\":[{\"question\":\"Which?\",\"kind\":null}]}"] = "could not be read",
                ["{\"questions\":\"Which?\"}"] = "could not be read",
                ["{\"questions\":[{\"question\":\"Which?\",\"kind\":\"SingleChoice\",\"options\":[{\"label\":\"a\"},null]}]}"] = "option 2 has no label",
                ["{\"questions\":[{\"question\":\"Fine?\",\"kind\":\"YesNo\"},{\"question\":\"Go?\",\"kind\":\"YesNo\",\"recommendation\":0}]}"] = "Question 2"
            };
            foreach (KeyValuePair<string, string> one in wrong)
            {
                string refused = JsonHelper.Serialize(await ToolAsync(h, owner, thread, one.Key).ConfigureAwait(false));
                AssertContains(one.Value, refused, one.Key);
                AssertFalse(refused.Contains(Constants.ConversationQuestionSetIdPrefix, StringComparison.Ordinal), one.Key);
            }

            AssertEqual(0, (await MessagesAsync(h, thread).ConfigureAwait(false)).Count, "no card");
            AssertNull(await h.Threads.Questions.ReadOpenAsync(thread).ConfigureAwait(false), "nothing blocks the corrected call");
            AssertContains(Constants.ConversationQuestionSetIdPrefix, JsonHelper.Serialize(await ToolAsync(h, owner, thread, Good).ConfigureAwait(false)));
        }

        private static async Task NoApprovalAsync(AskTestHarness h)
        {
            RegisterTool(h);
            AuthContext owner = Person(Constants.DefaultUserId);
            Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
            Conversation thread = await ThreadAsync(h, owner, executive).ConfigureAwait(false);
            AssertEqual(0, (await h.Db.Driver.AuthorityItems.EnumerateHeldAsync(Constants.DefaultTenantId, executive.Id).ConfigureAwait(false)).Count, "it holds nothing");
            await h.CallAsync("cancel_voyage", "{\"voyageId\":\"vyg_x\"}", owner, thread.Id, executive.Id).ConfigureAwait(false);
            AssertEqual(1, (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, ProposalStatusEnum.Pending).ConfigureAwait(false)).Count, "the gate is in place");
            AssertContains("End your turn now", JsonHelper.Serialize(await ToolAsync(h, owner, thread, Good, executive.Id).ConfigureAwait(false)));
            AssertEqual(1, (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, ProposalStatusEnum.Pending).ConfigureAwait(false)).Count, "and asking does not reach it");
            AssertEqual(executive.Id, (await h.Threads.Questions.ReadOpenAsync(thread).ConfigureAwait(false))!.EmployeeId);
        }

        private static async Task TypedDuringTurnAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            TaskCompletionSource<bool> gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            h.Runner.Gate = gate;
            await SendAsync(h, owner, thread, "begin").ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            await SendAsync(h, owner, thread, "2").ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Superseded, (await StoredAsync(h, set).ConfigureAwait(false)).State, "closed at once");
            AssertEqual(1, h.Runner.Calls.Count, "the message waits");
            h.Runner.Gate = null;
            gate.SetResult(true);
            await UntilCallsAsync(h, 2).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertContains("Your questions (" + set.Id + ") were open", h.Runner.Calls[1].Prompt);
            AssertContains("2. PostgreSQL", h.Runner.Calls[1].Prompt, "what the number means");
        }

        private static async Task RaceAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            QuestionAnswerService answers = Answers(h);
            for (int round = 0; round < 8; round++)
            {
                string typed = "typed in round " + round + ".";
                string answer = "answered in round " + round + ".";
                int before = h.Runner.Calls.Count;
                ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
                Task<bool> answered = Task.Run(() => WonAsync(() => answers.AnswerAsync(owner, thread.Id, set.Id, Request(1, answer))));
                Task<bool> dismissed = Task.Run(() => WonAsync(() => answers.DismissAsync(owner, thread.Id, set.Id)));
                Task sent = Task.Run(() => SendAsync(h, owner, thread, typed));
                await Task.WhenAll(answered, dismissed, sent).ConfigureAwait(false);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);

                ConversationQuestionSet closed = await StoredAsync(h, set).ConfigureAwait(false);
                AssertEqual(closed.State == ConversationQuestionStateEnum.Answered, answered.Result, "round " + round + " " + closed.State);
                AssertEqual(closed.State == ConversationQuestionStateEnum.Dismissed, dismissed.Result, "round " + round + " " + closed.State);
                AssertEqual(answered.Result ? 1 : 0, closed.Answers.Count, "a lost answer leaves nothing behind");
                string prompts = String.Join("\n", h.Runner.Calls.Skip(before).Select(c => c.Prompt));
                AssertContains(typed, prompts, "an ordinary message is always handled");
                List<ConversationMessage> said = (await MessagesAsync(h, thread).ConfigureAwait(false)).Where(m => m.Role == ConversationMessageRoleEnum.User).ToList();
                AssertEqual(answered.Result ? 1 : 0, said.Count(m => m.ContentText.Contains(answer, StringComparison.Ordinal)), "round " + round);
                AssertEqual(1, said.Count(m => m.ContentText == typed), "round " + round);
                AssertEqual(1, h.Events.Count(e => e.EventType == ConversationQuestionService.ClosedEvent && JsonHelper.Serialize(e.Payload).Contains(set.Id, StringComparison.Ordinal)), "announced once");
            }
        }

        private static async Task NoTurnAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
            Conversation thread = await ThreadAsync(h, owner, executive).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            Captain captain = (await h.Db.Driver.Captains.ReadAsync(thread.CaptainId!).ConfigureAwait(false))!;
            captain.Active = false;
            await h.Db.Driver.Captains.UpdateAsync(captain, updateActive: true).ConfigureAwait(false);
            await AssertThrowsAsync<InvalidOperationException>(() => Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(1, "x"))).ConfigureAwait(false);
            captain.Active = true;
            await h.Db.Driver.Captains.UpdateAsync(captain, updateActive: true).ConfigureAwait(false);
            AssertTrue(await h.Db.Driver.Employees.RetireAsync(executive, null, null).ConfigureAwait(false), "retired");
            await AssertThrowsAsync<InvalidOperationException>(() => Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(1, "x"))).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Open, (await StoredAsync(h, set).ConfigureAwait(false)).State, "the answer is not lost with it");
            AssertEqual(0, await h.PendingAsync(thread.Id).ConfigureAwait(false));
            AssertEqual(ConversationQuestionStateEnum.Dismissed, (await Answers(h).DismissAsync(owner, thread.Id, set.Id).ConfigureAwait(false)).State, "it can still be put away");
        }

        private static async Task SharedAsync(AskTestHarness h)
        {
            AuthContext owner = await h.CreatePersonAsync("boss").ConfigureAwait(false);
            AuthContext member = await h.CreatePersonAsync("member").ConfigureAwait(false);
            AuthContext outside = await h.CreatePersonAsync("outside").ConfigureAwait(false);
            foreach (AuthContext person in new[] { owner, member, outside }) person.CredentialKind = CredentialKindEnum.Session;
            Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
            await new OfficeService(h.Db.Driver).SetMemberAsync(owner, executive.Id, member.UserId!, false).ConfigureAwait(false);
            Conversation thread = await ThreadAsync(h, owner, executive).ConfigureAwait(false);
            await h.Threads.UpdateConversationAsync(owner, thread.Id, new ConversationUpdateRequest { Shared = true }).ConfigureAwait(false);
            InboxService inbox = new InboxService(h.Db.Driver, h.Logging, h.Settings);
            string[] kind = new[] { InboxItemKinds.Question };

            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            AssertEqual(1L, await inbox.CountAsync(owner, kind).ConfigureAwait(false));
            AssertEqual(1L, await inbox.CountAsync(member, kind).ConfigureAwait(false), "it waits for whoever may write there");
            AssertEqual(0L, await inbox.CountAsync(outside, kind).ConfigureAwait(false));
            await AssertThrowsAsync<KeyNotFoundException>(() => Answers(h).AnswerAsync(outside, thread.Id, set.Id, Request(1, "x"))).ConfigureAwait(false);
            string messageId = (await Answers(h).AnswerAsync(member, thread.Id, set.Id, Request(1, "from the member")).ConfigureAwait(false)).MessageId;
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertEqual(member.UserId, (await h.Db.Driver.ConversationMessages.ReadAsync(Constants.DefaultTenantId, messageId).ConfigureAwait(false))!.UserId, "their words, not the owner's");
            AssertEqual(member.UserId, (await StoredAsync(h, set).ConfigureAwait(false)).ClosedByUserId);
            AssertEqual(0L, await inbox.CountAsync(owner, kind).ConfigureAwait(false), "gone for everyone");
            AssertEqual(0L, await inbox.CountAsync(member, kind).ConfigureAwait(false));

            ConversationQuestionSet second = await AskAsync(h, thread).ConfigureAwait(false);
            await h.Threads.UpdateConversationAsync(owner, thread.Id, new ConversationUpdateRequest { Shared = false }).ConfigureAwait(false);
            AssertEqual(0L, await inbox.CountAsync(member, kind).ConfigureAwait(false), "private again");
            await AssertThrowsAsync<KeyNotFoundException>(() => Answers(h).AnswerAsync(member, thread.Id, second.Id, Request(1, "x"))).ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => Answers(h).DismissAsync(member, thread.Id, second.Id)).ConfigureAwait(false);
            AssertEqual(1L, await inbox.CountAsync(owner, kind).ConfigureAwait(false));
        }

        private static async Task CancelledAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            using CancellationTokenSource stop = new CancellationTokenSource();
            stop.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => h.Threads.Questions.AskAsync(Run(thread), Database(), stop.Token)).ConfigureAwait(false);
            AssertNull(await h.Threads.Questions.ReadOpenAsync(thread).ConfigureAwait(false));
            AssertEqual(0, h.EventsFor(owner.UserId!, ConversationQuestionService.AskedEvent).Count, "nobody is told");
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);

            // A client that hangs up before its answer counts has not answered.
            await AssertThrowsAsync<OperationCanceledException>(() => Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(1, "x"), stop.Token)).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Open, (await StoredAsync(h, set).ConfigureAwait(false)).State);
        }

        private static async Task NeverShownAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            Conversation other = await ThreadAsync(h, owner).ConfigureAwait(false);
            // As far as an ask got when the process ended between the set and its message.
            ConversationQuestionSet lost = await h.Db.Driver.ConversationQuestions.CreateAsync(new ConversationQuestionSet
            {
                TenantId = thread.TenantId!, UserId = owner.UserId!, ConversationId = thread.Id, MessageId = new ConversationMessage().Id, Questions = Database().Select(q => q!).ToList()
            }).ConfigureAwait(false);
            ConversationQuestionSet shown = await AskAsync(h, other).ConfigureAwait(false);
            await h.Turns.ResumeAsync().ConfigureAwait(false);
            AssertNull(await h.Db.Driver.ConversationQuestions.ReadAsync(lost.TenantId, lost.Id).ConfigureAwait(false));
            AssertEqual(ConversationQuestionStateEnum.Open, (await StoredAsync(h, shown).ConfigureAwait(false)).State);
            await AskAsync(h, thread).ConfigureAwait(false);
        }

        private static async Task SecretsAsync(AskTestHarness h)
        {
            string value = SecretGrantFixture.Canary();
            DeliveredSecrets.Register("msn_question_secret", value);
            try
            {
                AuthContext owner = Person(Constants.DefaultUserId);
                Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
                List<ConversationQuestion?> leaky = Database();
                leaky[0]!.Question = "Is " + value + " right?";
                leaky[0]!.Options[1].Detail = "uses " + value;
                await h.Threads.Questions.AskAsync(Run(thread), leaky).ConfigureAwait(false);
                await SendAsync(h, owner, thread, "the first").ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
                await Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(1, "use " + value)).ConfigureAwait(false);
                await UntilCallsAsync(h, 2).ConfigureAwait(false);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);

                List<ConversationMessage> messages = await MessagesAsync(h, thread).ConfigureAwait(false);
                AssertEqual(2, messages.Count(m => m.QuestionSet != null), "both sets are looked at");
                string stored = JsonHelper.Serialize(messages) + String.Join("\n", messages.Select(m => m.ContentText)) + String.Join("\n", messages.Where(m => m.QuestionSet != null).SelectMany(m => m.QuestionSet!.Questions.Select(q => q.Question + q.Options[1].Detail).Concat(m.QuestionSet.Answers.Select(a => a.Text))));
                AssertContains("REDACTED", stored.ToUpperInvariant(), "it was there and is masked");
                AssertFalse(stored.Contains(value, StringComparison.Ordinal), "stored");
                AssertContains("were open when the person wrote", h.Runner.Calls[0].Prompt);
                AssertFalse(h.Runner.Calls.Any(c => c.Prompt.Contains(value, StringComparison.Ordinal)), "prompts");
            }
            finally
            {
                DeliveredSecrets.EndRun("msn_question_secret", DateTime.UtcNow.AddDays(-2));
            }
        }

        private static async Task LinesAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await h.Threads.Questions.AskAsync(Run(thread), new List<ConversationQuestion?> { new ConversationQuestion { Kind = ConversationQuestionKindEnum.YesNo, Question = "Two hosts are left:\r\n- alpha\n- beta" } }).ConfigureAwait(false);
            ConversationQuestionAnswerRequest yes = new ConversationQuestionAnswerRequest { Answers = new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 1 } } } };
            string id = (await Answers(h).AnswerAsync(owner, thread.Id, set.Id, yes).ConfigureAwait(false)).MessageId;
            AssertEqual("> Two hosts are left:\n> - alpha\n> - beta\n\nYes", (await h.Db.Driver.ConversationMessages.ReadAsync(Constants.DefaultTenantId, id).ConfigureAwait(false))!.ContentText);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
        }

        private static async Task ClientGoneAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Action<string, string, string, object> record = h.Threads.OnUserEvent!;
            foreach (bool afterwards in new[] { false, true })
            {
                Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
                ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
                int calls = h.Runner.Calls.Count;
                using CancellationTokenSource gone = new CancellationTokenSource();
                bool stored = false;
                // The client goes with the first event about its stored message, or with the one after it, which is the last
                // thing that storing a message does.
                h.Threads.OnUserEvent = (tenantId, userId, eventType, payload) =>
                {
                    record(tenantId, userId, eventType, payload);
                    if (eventType == "conversation.message") stored = true;
                    if (stored && (!afterwards || eventType == "conversation.changed")) gone.Cancel();
                };
                Task<AskTurnStart> sending = h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "the first one" }, gone.Token);
                if (afterwards) AssertEqual(202, (await sending.ConfigureAwait(false)).StatusCode);
                else await AssertThrowsAsync<OperationCanceledException>(() => sending).ConfigureAwait(false);
                AssertTrue(gone.IsCancellationRequested, "the client did hang up");
                h.Threads.OnUserEvent = record;

                // What was stored waits like any message; the next one starts the turn that reads both.
                if (!afterwards) await SendAsync(h, owner, thread, "are you there?").ConfigureAwait(false);
                await UntilCallsAsync(h, calls + 1).ConfigureAwait(false);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertEqual(calls + 1, h.Runner.Calls.Count, "one turn");
                AssertContains("the first one", h.Runner.Calls[calls].Prompt);
                AssertContains("Your questions (" + set.Id + ") were open", h.Runner.Calls[calls].Prompt);
                ConversationQuestionSet closed = await StoredAsync(h, set).ConfigureAwait(false);
                AssertEqual(ConversationQuestionStateEnum.Superseded, closed.State);
                AssertEqual((await MessagesAsync(h, thread).ConfigureAwait(false)).Last(m => m.Role == ConversationMessageRoleEnum.User).Id, closed.AnswerMessageId);
                AssertNull(await h.Threads.Questions.ReadOpenAsync(thread).ConfigureAwait(false), "the next questions can be asked");
            }

            AssertEqual(2, h.EventsFor(owner.UserId!, ConversationQuestionService.ClosedEvent).Count, "each is told closed once");
        }

        private static async Task RunMessageAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            await SendAsync(h, Run(thread), thread, "a word from a run").ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertContains("a word from a run", h.Runner.Calls[0].Prompt);
            AssertFalse(h.Runner.Calls[0].Prompt.Contains("were open when the person wrote", StringComparison.Ordinal), "the person wrote nothing");
            AssertEqual(ConversationQuestionStateEnum.Open, (await StoredAsync(h, set).ConfigureAwait(false)).State);
            await Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(1, "mine")).ConfigureAwait(false);
            await UntilCallsAsync(h, 2).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Answered, (await StoredAsync(h, set).ConfigureAwait(false)).State);
        }

        private static async Task LostThenDismissedAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.InboxItemFiled, () => SendAsync(h, owner, thread, "lost words")).ConfigureAwait(false));
            ConversationService threads = new ConversationService(h.Db.Driver, h.Settings, h.Logging);
            AskTurnCoordinator turns = Restarted(h, threads);
            await turns.ResumeAsync().ConfigureAwait(false);
            await new QuestionAnswerService(h.Db.Driver, threads, turns).DismissAsync(owner, thread.Id, set.Id).ConfigureAwait(false);
            ConversationQuestionSet dismissed = await StoredAsync(h, set).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Dismissed, dismissed.State);
            AssertNull(dismissed.AnswerMessageId, "the message that never arrived is not its answer");
            AssertEqual(owner.UserId, dismissed.ClosedByUserId);

            // A closed set is history: a later stored message changes nothing about it.
            ConversationMessage later = await threads.AppendMessageAsync(thread, new ConversationMessage { UserId = owner.UserId, Role = ConversationMessageRoleEnum.User, ContentText = "later" }, false).ConfigureAwait(false);
            await h.Db.Driver.ConversationQuestions.SetReplyAsync(set.Id, later.Id, owner.UserId).ConfigureAwait(false);
            AssertNull((await StoredAsync(h, set).ConfigureAwait(false)).AnswerMessageId);
            AssertEqual(0, (await h.Db.Driver.ConversationQuestions.EnumerateRepliedAsync(null, 100).ConfigureAwait(false)).Count);

            // The list of what is left to close does find an open one, and only in its own conversation.
            ConversationQuestionSet next = await AskAsync(h, thread).ConfigureAwait(false);
            await h.Db.Driver.ConversationQuestions.SetReplyAsync(next.Id, later.Id, owner.UserId).ConfigureAwait(false);
            AssertEqual(next.Id, (await h.Db.Driver.ConversationQuestions.EnumerateRepliedAsync(thread.Id, 100).ConfigureAwait(false)).Single().Id);
            AssertEqual(0, (await h.Db.Driver.ConversationQuestions.EnumerateRepliedAsync((await ThreadAsync(h, owner).ConfigureAwait(false)).Id, 100).ConfigureAwait(false)).Count);
            AssertEqual(0, h.Runner.Calls.Count, "no turn for lost words or a dismissal");
        }

        private static async Task KeptAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskTwoAsync(h, thread).ConfigureAwait(false);
            IConversationQuestionMethods db = h.Db.Driver.ConversationQuestions;
            AssertEqual(0, (await db.ReadKeptAnswersAsync(set.TenantId, set.Id).ConfigureAwait(false)).Count, "none at first");
            ConversationQuestionAnswer first = new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 2 } };
            ConversationQuestionAnswer second = new ConversationQuestionAnswer { Question = 2, Text = "It's \"quoted\"\nand \u00e9" };
            AssertTrue(await db.TryKeepAnswersAsync(set.TenantId, set.Id, new List<ConversationQuestionAnswer> { first, second }).ConfigureAwait(false));
            List<ConversationQuestionAnswer> kept = await db.ReadKeptAnswersAsync(set.TenantId, set.Id).ConfigureAwait(false);
            AssertEqual("1:2:,2::" + second.Text, String.Join(",", kept.Select(a => a.Question + ":" + String.Join("+", a.Choices) + ":" + a.Text)));
            AssertEqual(0, (await db.ReadKeptAnswersAsync("ten_other", set.Id).ConfigureAwait(false)).Count, "another tenant reads none");
            AssertFalse(await db.TryKeepAnswersAsync("ten_other", set.Id, new List<ConversationQuestionAnswer>()).ConfigureAwait(false), "and changes none");

            AssertEqual(0, (await StoredAsync(h, set).ConfigureAwait(false)).Answers.Count, "by id");
            AssertEqual(0, (await db.ReadOpenAsync(set.TenantId, thread.Id).ConfigureAwait(false))!.Answers.Count, "open");
            AssertEqual(0, (await db.ReadLatestAsync(set.TenantId, thread.Id).ConfigureAwait(false))!.Answers.Count, "latest");
            AssertEqual(0, (await db.EnumerateOpenAsync(set.TenantId, null, 10).ConfigureAwait(false)).Single().Answers.Count, "list");
            AssertEqual(0, (await db.EnumerateByTurnAsync(set.TenantId, set.TurnId!).ConfigureAwait(false)).Single().Answers.Count, "by turn");
            AssertEqual(0, (await MessagesAsync(h, thread).ConfigureAwait(false)).Single(m => m.QuestionSet != null).QuestionSet!.Answers.Count, "what the API shows");

            AssertTrue(await db.TryKeepAnswersAsync(set.TenantId, set.Id, new List<ConversationQuestionAnswer> { first }).ConfigureAwait(false));
            AssertEqual(1, (await db.ReadKeptAnswersAsync(set.TenantId, set.Id).ConfigureAwait(false)).Count, "replaced");
            AssertTrue(await db.TryKeepAnswersAsync(set.TenantId, set.Id, new List<ConversationQuestionAnswer>()).ConfigureAwait(false));
            AssertEqual(0, (await db.ReadKeptAnswersAsync(set.TenantId, set.Id).ConfigureAwait(false)).Count, "taken back");

            await Answers(h).DismissAsync(owner, thread.Id, set.Id).ConfigureAwait(false);
            AssertFalse(await db.TryKeepAnswersAsync(set.TenantId, set.Id, new List<ConversationQuestionAnswer> { first }).ConfigureAwait(false), "a closed set");
            AssertEqual(0, (await StoredAsync(h, set).ConfigureAwait(false)).Answers.Count);
            ConversationQuestionSet next = await AskTwoAsync(h, thread).ConfigureAwait(false);
            AssertEqual(next.Id, (await db.ReadLatestAsync(set.TenantId, thread.Id).ConfigureAwait(false))!.Id, "the newest set");
            AssertNull(await db.ReadLatestAsync("ten_other", thread.Id).ConfigureAwait(false));
        }

        private static async Task KeptDroppedAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            IConversationQuestionMethods db = h.Db.Driver.ConversationQuestions;
            List<ConversationQuestionAnswer> first = new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 2 } } };
            foreach (string way in new[] { "dismissed", "typed", "typed and cut off", "answered" })
            {
                Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
                ConversationQuestionSet set = await AskTwoAsync(h, thread).ConfigureAwait(false);
                AssertTrue(await db.TryKeepAnswersAsync(set.TenantId, set.Id, first).ConfigureAwait(false));
                if (way == "dismissed") await Answers(h).DismissAsync(owner, thread.Id, set.Id).ConfigureAwait(false);
                else if (way == "typed") await SendAsync(h, owner, thread, "never mind").ConfigureAwait(false);
                else if (way == "typed and cut off")
                {
                    AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.InboxMessageStored, () => SendAsync(h, owner, thread, "never mind")).ConfigureAwait(false));
                    AssertEqual(0, (await db.EnumerateRepliedAsync(thread.Id, 1).ConfigureAwait(false)).Single().Answers.Count, "the close that is made up for takes none");
                    await h.Threads.Questions.FinishSupersededAsync(thread).ConfigureAwait(false);
                }
                else
                {
                    await Answers(h).AnswerAsync(owner, thread.Id, set.Id, new ConversationQuestionAnswerRequest
                    {
                        Answers = new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 1 } }, new ConversationQuestionAnswer { Question = 2, Text = "other" } }
                    }).ConfigureAwait(false);
                }

                ConversationQuestionSet stored = await StoredAsync(h, set).ConfigureAwait(false);
                AssertNotEqual(ConversationQuestionStateEnum.Open, stored.State, way);
                AssertEqual(way == "answered" ? "1:,:other" : "", String.Join(",", stored.Answers.Select(a => String.Join("+", a.Choices) + ":" + a.Text)), way);
                AssertEqual(0, (await db.ReadKeptAnswersAsync(set.TenantId, set.Id).ConfigureAwait(false)).Count, way);
            }
        }

        private static async Task KeptNoteAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskTwoAsync(h, thread).ConfigureAwait(false);
            await h.Db.Driver.ConversationQuestions.TryKeepAnswersAsync(set.TenantId, set.Id, new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = 1, Choices = new List<int> { 2 } } }).ConfigureAwait(false);
            await SendAsync(h, owner, thread, "Ask me tomorrow").ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            string prompt = h.Runner.Calls[0].Prompt;
            AssertContains("Question 1: Which database?\nAnswer: PostgreSQL", prompt);
            AssertContains("These had no answer yet:\n\nQuestion 2 of 2: Why?", prompt);

            ConversationQuestionSet longest = new ConversationQuestionSet();
            for (int i = 0; i < ConversationQuestionSet.MaxQuestions; i++) longest.Questions.Add(new ConversationQuestion { Kind = ConversationQuestionKindEnum.OpenText, Question = new string('q', ConversationQuestion.MaxQuestionLength) });
            for (int given = 0; given <= ConversationQuestionSet.MaxQuestions; given++)
            {
                string note = ConversationQuestionText.SupersededNote(longest, Enumerable.Range(1, given).Select(n => new ConversationQuestionAnswer { Question = n, Text = "start" + n + new string('a', ConversationQuestionAnswer.MaxTextLength - 6) }).ToList());
                AssertTrue(note.Length <= InboxSection.MaxBodyLength, given + " answers make " + note.Length);
                for (int n = 1; n <= given; n++) AssertContains("start" + n, note);
                if (given < ConversationQuestionSet.MaxQuestions) AssertContains("Question " + (given + 1) + " of 4", note);
            }
        }

        private static Task<ConversationQuestionSet> AskTwoAsync(AskTestHarness h, Conversation thread)
        {
            List<ConversationQuestion?> questions = Database();
            questions.Add(new ConversationQuestion { Kind = ConversationQuestionKindEnum.OpenText, Question = "Why?" });
            return h.Threads.Questions.AskAsync(Run(thread), questions);
        }

        private static async Task MemberStoppedAsync(AskTestHarness h)
        {
            AuthContext owner = await h.CreatePersonAsync("chief").ConfigureAwait(false);
            AuthContext member = await h.CreatePersonAsync("helper").ConfigureAwait(false);
            foreach (AuthContext person in new[] { owner, member }) person.CredentialKind = CredentialKindEnum.Session;
            Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
            await new OfficeService(h.Db.Driver).SetMemberAsync(owner, executive.Id, member.UserId!, false).ConfigureAwait(false);
            Conversation thread = await ThreadAsync(h, owner, executive).ConfigureAwait(false);
            await h.Threads.UpdateConversationAsync(owner, thread.Id, new ConversationUpdateRequest { Shared = true }).ConfigureAwait(false);
            InboxService inbox = new InboxService(h.Db.Driver, h.Logging, h.Settings);
            string[] kind = new[] { InboxItemKinds.Question };
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.InboxMessageStored, () => SendAsync(h, member, thread, "PostgreSQL, says the helper")).ConfigureAwait(false));
            AssertEqual(1L, await inbox.CountAsync(owner, kind).ConfigureAwait(false), "as far as it got");

            AskTurnCoordinator turns = Restarted(h, new ConversationService(h.Db.Driver, h.Settings, h.Logging));
            await turns.ResumeAsync().ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => turns.ActiveTurnId(thread.Id) == null && await h.PendingAsync(thread.Id).ConfigureAwait(false) == 0, 30000).ConfigureAwait(false), "idle");
            ConversationQuestionSet closed = await StoredAsync(h, set).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Superseded, closed.State);
            AssertEqual(member.UserId, closed.ClosedByUserId, "who wrote, not who owns the conversation");
            AssertEqual(0L, await inbox.CountAsync(owner, kind).ConfigureAwait(false));
            AssertEqual(0L, await inbox.CountAsync(member, kind).ConfigureAwait(false));
            AssertEqual(1, h.Runner.Calls.Count);
        }

        private static AskTurnCoordinator Restarted(AskTestHarness h, ConversationService threads)
        {
            return new AskTurnCoordinator(h.Db.Driver, threads, h.Runner, new StubTurnDispatcher(h.Db.Driver), new RunTokenService(h.Db.Driver, h.Logging), null, h.Settings, h.Logging);
        }

        private static void RegisterTool(AskTestHarness h)
        {
            McpQuestionTools.Register((name, description, schema, handler) => h.Gated[name] = h.Actions.WrapTool(name, handler), h.Threads.Questions);
        }

        // As the MCP server calls it for the run of a turn.
        private static async Task<object> ToolAsync(AskTestHarness h, AuthContext owner, Conversation thread, string arguments, string? employeeId = null)
        {
            Dictionary<string, string> claims = new Dictionary<string, string>
            {
                ["tenantId"] = owner.TenantId!, ["userId"] = owner.UserId!, ["isAdmin"] = "false", ["isTenantAdmin"] = "true", ["conversationId"] = thread.Id, ["turnId"] = "trn_x"
            };
            if (employeeId != null) claims["employeeId"] = employeeId;
            using JsonDocument document = JsonDocument.Parse(arguments);
            using (RpcCallContext.Push(new RpcCallContext(owner.UserId, claims)))
                return await h.Gated[McpQuestionTools.AskTool](document.RootElement.Clone()).ConfigureAwait(false);
        }

        private static async Task<ConversationQuestionSet> AskedAsync(AskTestHarness h, AuthContext owner, string arguments)
        {
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            string result = JsonHelper.Serialize(await ToolAsync(h, owner, thread, arguments).ConfigureAwait(false));
            ConversationQuestionSet? set = await h.Threads.Questions.ReadOpenAsync(thread).ConfigureAwait(false);
            AssertNotNull(set, arguments + " gave " + result);
            AssertContains(set!.Id, result);
            return set;
        }

        private static async Task<bool> WonAsync(Func<Task> act)
        {
            try
            {
                await act().ConfigureAwait(false);
                return true;
            }
            catch (ConversationQuestionRefusedException ex)
            {
                AssertEqual(ConversationQuestionRefusedException.ClosedCode, ex.Code);
                return false;
            }
        }

        private static ConversationQuestionAnswerRequest Request(int question, string text)
        {
            return new ConversationQuestionAnswerRequest { Answers = new List<ConversationQuestionAnswer> { new ConversationQuestionAnswer { Question = question, Text = text } } };
        }

        private static List<ConversationQuestion?> Database()
        {
            ConversationQuestion question = new ConversationQuestion { Kind = ConversationQuestionKindEnum.SingleChoice, Question = "Which database?" };
            question.Options.Add(new ConversationQuestionOption { Label = "SQLite" });
            question.Options.Add(new ConversationQuestionOption { Label = "PostgreSQL" });
            return new List<ConversationQuestion?> { question };
        }

        private static AuthContext Person(string userId)
        {
            AuthContext person = AskTestHarness.User(userId);
            person.CredentialKind = CredentialKindEnum.Session;
            return person;
        }

        private static AuthContext Run(Conversation thread)
        {
            AuthContext run = AskTestHarness.User(thread.UserId!);
            run.ConversationId = thread.Id;
            run.TurnId = "trn_x";
            return run;
        }

        private static Task<ConversationQuestionSet> AskAsync(AskTestHarness h, Conversation thread)
        {
            return h.Threads.Questions.AskAsync(Run(thread), Database());
        }

        private static QuestionAnswerService Answers(AskTestHarness h)
        {
            return new QuestionAnswerService(h.Db.Driver, h.Threads, h.Turns);
        }

        private static async Task<ConversationQuestionSet> StoredAsync(AskTestHarness h, ConversationQuestionSet set)
        {
            return (await h.Db.Driver.ConversationQuestions.ReadAsync(set.TenantId, set.Id).ConfigureAwait(false))!;
        }

        private static async Task<List<ConversationMessage>> MessagesAsync(AskTestHarness h, Conversation thread)
        {
            return (await h.Threads.EnumerateMessagesAsync(Person(thread.UserId!), thread.Id, null).ConfigureAwait(false))!.Messages;
        }

        private static async Task<Conversation> ThreadAsync(AskTestHarness h, AuthContext owner, Employee? executive = null)
        {
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("ask-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            return await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id, EmployeeId = executive?.Id }).ConfigureAwait(false);
        }

        private static async Task SendAsync(AskTestHarness h, AuthContext who, Conversation thread, string text)
        {
            AskTurnStart start = await h.Turns.SendMessageAsync(who, thread.Id, new ConversationMessageSendRequest { Content = text }).ConfigureAwait(false);
            AssertEqual(202, start.StatusCode, start.Message ?? text);
        }

        private static async Task UntilCallsAsync(AskTestHarness h, int count)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count >= count), 30000).ConfigureAwait(false), "call " + count);
        }

        private static async Task UntilIdleAsync(AskTestHarness h, Conversation thread)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => h.Turns.ActiveTurnId(thread.Id) == null && await h.PendingAsync(thread.Id).ConfigureAwait(false) == 0, 30000).ConfigureAwait(false), "the conversation is idle");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<AskTestHarness, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                await body(h).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
