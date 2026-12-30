namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Approvals;
    using Armada.Tui.Services;
    using Armada.Tui.Screens.Ask;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>Question cards through the real transcript, modal and HTTP client.</summary>
    public sealed class TuiAskQuestionsSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.AskQuestions";
        private const string Reads = "/api/v1/conversations/ath_question/messages/enumerate";
        private const string Closed = "{\"Error\":\"Conflict\",\"Message\":\"These questions were dismissed.\",\"Data\":{\"Code\":\"QuestionClosed\"}}";
        private const string Path = "/api/v1/conversations/ath_question/questions/cqs_question";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(Suite, "Conversation question picker", new List<TestCaseDescriptor>
            {
                TuiCase.Sync(Suite, "all_kinds", "Blank defaults, four questions, recommended, Other and a single complete submission", AllKinds),
                TuiCase.Sync(Suite, "other", "Every question kind can be answered with Other alone", Other),
                TuiCase.Sync(Suite, "live", "Needs You focuses the card and live states become read-only", Live),
                TuiCase.Sync(Suite, "asked", "A live question event loads the new card", Asked),
                TuiCase.Sync(Suite, "stale_picker", "Live closure preserves typed words and refuses a stale submit", StalePicker),
                TuiCase.Sync(Suite, "dismiss", "Keyboard dismissal closes the card without an answer", Dismiss),
                TuiCase.Sync(Suite, "conflict", "409 reconciles the card and retains the form inputs", () => Failure(HttpStatusCode.Conflict)),
                TuiCase.Sync(Suite, "http_error", "HTTP failure keeps the answer for retry", () => Failure(HttpStatusCode.InternalServerError)),
                TuiCase.Sync(Suite, "empty", "An empty response is not reported as an answer", () => Failure(HttpStatusCode.OK)),
                TuiCase.Sync(Suite, "older_page", "A linked card on an older page is fetched and focused", OlderPage),
                TuiCase.Sync(Suite, "same_conversation", "The Needs You link focuses the card when its conversation is already open", SameConversation),
                TuiCase.Sync(Suite, "keyboard", "Every kind is answered with keys alone, and focus hints name them", Keyboard),
                TuiCase.Sync(Suite, "cancel", "Esc sends nothing and leaves the card open", Cancel),
                TuiCase.Sync(Suite, "dismiss_failure", "A failed dismissal is told, leaves the card open and can be repeated", DismissFailure),
                TuiCase.Sync(Suite, "conflict_open", "A 409 that leaves the set open shows the reason of the server, and the answer can be sent again", ConflictOpen),
                TuiCase.Sync(Suite, "conflict_older", "A 409 for a closed set reads a card above the newest page again", ConflictOlder),
                TuiCase.Sync(Suite, "late_read", "A read from before the questions closed does not open the card again", LateRead),
                TuiCase.Sync(Suite, "late_older_page", "An older page read before the questions closed shows the closed card", LateOlderPage),
                TuiCase.Sync(Suite, "older_failure", "A failed older page is asked for once and told once, and a person can retry", OlderFailure),
                TuiCase.Sync(Suite, "older_retry_key", "After a failed older page, Enter on Load earlier messages retries and the linked card takes the focus", OlderRetryKey),
                TuiCase.Sync(Suite, "dismiss_conflict_open", "A dismissal refused with a 409 that does not close the set shows the reason and leaves the card open", DismissConflictOpen)
            });
        }

        /// <summary>A populated set with every kind, shared by the terminal CLI tests.</summary>
        public static ConversationQuestionSet Set()
        {
            return new ConversationQuestionSet
            {
                Id = "cqs_question", ConversationId = "ath_question", MessageId = "amg_question",
                Questions = new List<ConversationQuestion>
                {
                    new ConversationQuestion { Question = "Pick a system", Header = "System", Kind = ConversationQuestionKindEnum.SingleChoice, Recommendation = 2, Options = Options() },
                    new ConversationQuestion { Question = "Pick targets", Kind = ConversationQuestionKindEnum.MultiChoice, Recommendation = 1, Options = Options() },
                    new ConversationQuestion { Question = "Continue?", Kind = ConversationQuestionKindEnum.YesNo, Recommendation = 1 },
                    new ConversationQuestion { Question = "Any notes?", Kind = ConversationQuestionKindEnum.OpenText }
                }
            };
        }

        private static List<ConversationQuestionOption> Options() => new List<ConversationQuestionOption>
        {
            new ConversationQuestionOption { Label = "Linux", Detail = "Server first" }, new ConversationQuestionOption { Label = "Windows", Detail = "Desktop next" }
        };

        private static AskFixtures Fixture(ConversationQuestionSet set)
        {
            AskFixtures fx = new AskFixtures();
            fx.AddThread(AskFixtures.Thread(set.ConversationId, "Questions"), new ConversationMessage
            {
                Id = set.MessageId, ConversationId = set.ConversationId, Sequence = 1, Role = ConversationMessageRoleEnum.Assistant,
                Kind = ConversationMessageKindEnum.Question, QuestionSet = set
            });
            return fx;
        }

        private static AskScreen Screen(TuiTestHost host, AskFixtures fx)
        {
            AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.Messages.Count > 0), "question loaded");
            AssertTrue(fx.Stub.Saw("POST", "/api/v1/conversations/ath_question/messages/enumerate"), "capture sees the known load before any action");
            AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
            screen.Scope.Focus(screen.Transcript);
            AssertTrue(screen.Transcript.SelectQuestion("cqs_question"), "focus card");
            return screen;
        }

        private static string Transcript(AskScreen screen)
        {
            screen.Transcript.Layout(100);
            return String.Join("\n", screen.Transcript.PlainLines());
        }

        private static FormModal Open(TuiTestHost host)
        {
            host.Press("enter");
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "picker opened with Enter");
            return (FormModal)host.App.Modals.Top!;
        }

        private static List<T> Fields<T>(FormModal modal) => modal.Form.Rows.Select(r => r.Field).OfType<T>().ToList();

        private static void AllKinds()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.On("POST", Path + "/answer", body =>
            {
                set.Answers = ArmadaJson.Deserialize<ConversationQuestionAnswerRequest>(body)!.Answers;
                set.State = ConversationQuestionStateEnum.Answered;
                return StubHttpHandler.Response(HttpStatusCode.OK, ArmadaJson.Serialize(new ConversationQuestionAnswerResponse { QuestionSet = set }));
            });
            using TuiTestHost host = TuiCase.SignedIn(130, 45, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            AssertContains("recommended", Transcript(screen));
            FormModal modal = Open(host);
            List<SelectField<int>> single = Fields<SelectField<int>>(modal);
            AssertTrue(single.All(f => f.Value == 0), "recommendations are never preselected");
            AssertTrue(Fields<CheckField>(modal).All(f => !f.Value), "multi choices start empty");
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => modal.Error != null), "empty form is refused");
            AssertEqual(0, fx.Stub.CountFor("POST", Path + "/answer"), "no incomplete request");
            // Exercise the actual keyboard picker; the remaining fields use their public widget seams.
            host.Press("enter").Press("down").Press("down").Press("enter");
            AssertTrue(host.PumpUntil(() => ReferenceEquals(host.App.Modals.Top, modal) && single[0].Value == 2), "second option selected with the keyboard");
            single[1].SetValue(1);
            foreach (CheckField check in Fields<CheckField>(modal)) check.SetValue(true);
            List<MultilineField> text = Fields<MultilineField>(modal);
            for (int i = 0; i < text.Count; i++) text[i].Value = "Other " + (i + 1);
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => !host.App.Modals.IsActive), "sent and closed");
            ConversationQuestionAnswerRequest sent = fx.Stub.LastBody<ConversationQuestionAnswerRequest>("POST", Path + "/answer");
            AssertEqual(4, sent.Answers.Count, "all four questions");
            AssertEqual("2", String.Join(",", sent.Answers[0].Choices));
            AssertEqual("1,2", String.Join(",", sent.Answers[1].Choices));
            AssertEqual("1", String.Join(",", sent.Answers[2].Choices));
            AssertEqual(0, sent.Answers[3].Choices.Count);
            AssertTrue(sent.Answers.All(a => a.Text == "Other " + a.Question), "Other beside every kind");
            AssertTrue(host.PumpUntil(() => Transcript(screen).Contains("Answered")), "answer visible");
        }

        private static void Other()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.Json("POST", Path + "/answer", ArmadaJson.Serialize(new ConversationQuestionAnswerResponse { QuestionSet = new ConversationQuestionSet { Id = set.Id, ConversationId = set.ConversationId, State = ConversationQuestionStateEnum.Answered } }));
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            Screen(host, fx);
            FormModal modal = Open(host);
            foreach (MultilineField field in Fields<MultilineField>(modal)) field.Value = "My alternative";
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => !host.App.Modals.IsActive), "Other sends");
            AssertTrue(fx.Stub.LastBody<ConversationQuestionAnswerRequest>("POST", Path + "/answer").Answers.All(a => a.Choices.Count == 0 && a.Text == "My alternative"), "no implicit choices");
        }

        private static void Live()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            ApprovalItem item = ApprovalSources.FromOther(new InboxItem { QuestionSet = set, Kind = "question", Href = "/conversations/ath_question" }, null);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, item.Route!, fx.Stub);
            AssertTrue(host.PumpUntil(() => { host.Screen(); return ((AskScreen)host.Tui.Shell.Screen!).Transcript.SelectedKey == set.MessageId; }), "Needs You focuses its card");
            AskScreen screen = Screen(host, fx);
            foreach (ConversationQuestionStateEnum state in new[] { ConversationQuestionStateEnum.Answered, ConversationQuestionStateEnum.Dismissed, ConversationQuestionStateEnum.Superseded })
            {
                set.State = state;
                host.Tui.Context.Events.Inject(AskFixtures.Event("question.closed", new ConversationQuestionEvent { ConversationId = set.ConversationId, QuestionSet = set }));
                AssertTrue(host.PumpUntil(() => Transcript(screen).Contains(state.ToString())), "live closed state");
                screen.Transcript.SelectQuestion(set.Id);
                host.Press("enter").Press("d");
                AssertFalse(host.App.Modals.IsActive, "closed cards cannot be edited");
            }
            AssertEqual(0, fx.Stub.CountFor("POST", Path + "/dismiss"), "no write on closed card");
        }

        private static void Asked()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            ConversationMessage message = fx.Messages[set.ConversationId][0];
            fx.Messages[set.ConversationId].Clear();
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.Thread != null), "empty conversation loaded");
            AssertTrue(fx.Stub.Saw("POST", "/api/v1/conversations/ath_question/messages/enumerate"), "known request captured");
            fx.Messages[set.ConversationId].Add(message);
            host.Tui.Context.Events.Inject(AskFixtures.Event("question.asked", new ConversationQuestionEvent { ConversationId = set.ConversationId, QuestionSet = set }));
            AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.Messages.Any(m => m.QuestionSet?.Id == set.Id)), "question event fetched new message");
            AskScreen screen = Screen(host, fx);
            AssertContains("Pick targets", Transcript(screen));
        }

        private static void StalePicker()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            FormModal modal = Open(host);
            foreach (MultilineField field in Fields<MultilineField>(modal)) field.Value = "My draft";
            ConversationQuestionSet closed = ArmadaJson.Deserialize<ConversationQuestionSet>(ArmadaJson.Serialize(set))!;
            closed.State = ConversationQuestionStateEnum.Dismissed;
            fx.Messages[set.ConversationId][0].QuestionSet = closed;
            host.Tui.Context.Events.Inject(AskFixtures.Event("question.closed", new ConversationQuestionEvent { ConversationId = set.ConversationId, QuestionSet = closed }));
            AssertTrue(host.PumpUntil(() => Transcript(screen).Contains("Dismissed")), "closed while editing");
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => modal.Error != null), "stale submit refused locally");
            AssertTrue(Fields<MultilineField>(modal).All(f => f.Value == "My draft"), "live change preserves draft");
            AssertEqual(0, fx.Stub.CountFor("POST", Path + "/answer"), "no stale answer sent");
        }

        private static void Dismiss()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.On("POST", Path + "/dismiss", _ =>
            {
                set.State = ConversationQuestionStateEnum.Dismissed;
                return StubHttpHandler.Response(HttpStatusCode.OK, ArmadaJson.Serialize(set));
            });
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            host.Press("d");
            AssertTrue(host.PumpUntil(() => Transcript(screen).Contains("Dismissed")), "dismissed state");
            AssertEqual(1, fx.Stub.CountFor("POST", Path + "/dismiss"));
            AssertEqual(0, fx.Stub.CountFor("POST", Path + "/answer"));
        }

        private static void Failure(HttpStatusCode status)
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.On("POST", Path + "/answer", _ =>
            {
                if (status == HttpStatusCode.Conflict) set.State = ConversationQuestionStateEnum.Superseded;
                return StubHttpHandler.Response(status, status == HttpStatusCode.OK ? "null" : status == HttpStatusCode.Conflict ? Closed : "{\"Message\":\"Store is down\"}");
            });
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            FormModal modal = Open(host);
            foreach (MultilineField field in Fields<MultilineField>(modal)) field.Value = "Keep my words";
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => modal.Error != null), "failure shown");
            AssertTrue(Fields<MultilineField>(modal).All(f => f.Value == "Keep my words"), "draft retained");
            AssertEqual(1, fx.Stub.CountFor("POST", Path + "/answer"));
            if (status == HttpStatusCode.Conflict)
            {
                AssertContains("already closed", modal.Error!);
                AssertContains("Superseded", Transcript(screen));
            }
            else if (status == HttpStatusCode.InternalServerError)
                AssertContains("Store is down", modal.Error!);
        }

        private static AskFixtures Paged(ConversationQuestionSet set)
        {
            AskFixtures fx = Fixture(set);
            ConversationMessage card = fx.Messages[set.ConversationId][0];
            fx.OlderPages[set.ConversationId] = new List<ConversationMessage> { card };
            fx.Messages[set.ConversationId] = new List<ConversationMessage> { new ConversationMessage { Id = "amg_newer", ConversationId = set.ConversationId, Sequence = 50, Role = ConversationMessageRoleEnum.User, ContentText = "Newer" } };
            fx.HasMore[set.ConversationId] = true;
            return fx;
        }

        private static void OlderPage()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Paged(set);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question?question=cqs_question", fx.Stub);
            AssertTrue(host.PumpUntil(() => { host.Screen(); return ((AskScreen)host.Tui.Shell.Screen!).Transcript.SelectedKey == set.MessageId; }), "card from the older page has the focus");
        }

        private static void SameConversation()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Messages[set.ConversationId].Add(new ConversationMessage { Id = "amg_newer", ConversationId = set.ConversationId, Sequence = 50, Role = ConversationMessageRoleEnum.User, ContentText = "Newer" });
            ApprovalItem item = ApprovalSources.FromOther(new InboxItem { QuestionSet = set, Kind = "question", Href = "/conversations/ath_question" }, null);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.Messages.Count == 2), "conversation open");
            host.Screen();
            for (int visit = 0; visit < 2; visit++)
            {
                AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                screen.Scope.Focus(screen.Transcript);
                screen.Transcript.SelectQuestion(set.Id);
                host.Press("down");
                AssertEqual("amg_newer", screen.Transcript.SelectedKey, "another message has the focus first");
                if (visit > 0)
                {
                    host.Tui.Context.Navigate("/inbox");
                    AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is Armada.Tui.Screens.Operations.InboxScreen), "back in Needs You");
                }

                host.Tui.Context.Navigate(item.Route!);
                AssertTrue(host.PumpUntil(() => { host.Screen(); return (host.Tui.Shell.Screen as AskScreen)?.Transcript.SelectedKey == set.MessageId; }), "visit " + visit + " focuses the card");
            }
        }

        private static void Keyboard()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.Json("POST", Path + "/answer", ArmadaJson.Serialize(new ConversationQuestionAnswerResponse { QuestionSet = set }));
            using TuiTestHost host = TuiCase.SignedIn(80, 24, "/conversations/ath_question", fx.Stub);
            Screen(host, fx);
            string screen = host.Screen();
            AssertContains("Answer the question", screen, "focus hint");
            AssertContains("Dismiss", screen, "focus hint");
            FormModal modal = Open(host);
            host.Press("enter").Press("down").Press("enter");
            AssertTrue(host.PumpUntil(() => ReferenceEquals(host.App.Modals.Top, modal) && Fields<SelectField<int>>(modal)[0].Value == 1), "single choice picked");
            host.Press("tab").Type("one").Press("tab").Press("space").Press("tab").Press("space").Press("tab").Type("two").Press("tab");
            host.Press("enter").Press("down").Press("down").Press("enter");
            AssertTrue(host.PumpUntil(() => ReferenceEquals(host.App.Modals.Top, modal) && Fields<SelectField<int>>(modal)[1].Value == 2), "yes or no picked");
            host.Press("tab").Press("tab").Type("four").Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", Path + "/answer") == 1), "sent: " + modal.Error);
            List<ConversationQuestionAnswer> sent = fx.Stub.LastBody<ConversationQuestionAnswerRequest>("POST", Path + "/answer").Answers;
            AssertEqual("1:1:one|2:1,2:two|3:2:|4::four", String.Join("|", sent.Select(a => a.Question + ":" + String.Join(",", a.Choices) + ":" + a.Text)));
        }

        private static void Cancel()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            Open(host);
            host.Press("esc");
            AssertTrue(host.PumpUntil(() => !host.App.Modals.IsActive), "picker closed");
            AssertContains("Enter Answer the question", Transcript(screen), "still open");
            AssertEqual(0, fx.Stub.CountFor("POST", Path + "/answer") + fx.Stub.CountFor("POST", Path + "/dismiss"), "nothing sent");
            Open(host);
        }

        private static void DismissFailure()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.Json("POST", Path + "/dismiss", "{\"Message\":\"Store is down\"}", HttpStatusCode.InternalServerError);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            host.Press("d");
            AssertTrue(host.PumpUntil(() => host.Screen().Contains("Store is down")), "failure shown");
            AssertContains("Enter Answer the question", Transcript(screen), "still open");
            host.SettleRequests();
            host.Press("d");
            AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", Path + "/dismiss") == 2), "dismissal can be repeated");
        }

        private static ConversationQuestionSet Copy(ConversationQuestionSet set, ConversationQuestionStateEnum state)
        {
            ConversationQuestionSet copy = ArmadaJson.Deserialize<ConversationQuestionSet>(ArmadaJson.Serialize(set))!;
            copy.State = state;
            return copy;
        }

        private static string Page(bool hasMore, params ConversationMessage[] messages)
        {
            return ArmadaJson.Serialize(new ConversationMessagePage { Messages = messages.ToList(), HasMore = hasMore });
        }

        private static bool ReadsOlder(string body)
        {
            return ArmadaJson.Deserialize<ConversationMessageEnumerateQuery>(body)!.BeforeSequence.HasValue;
        }

        private static ConversationMessage Newer()
        {
            return new ConversationMessage { Id = "amg_newer", ConversationId = "ath_question", Sequence = 50, Role = ConversationMessageRoleEnum.User, ContentText = "Newer" };
        }

        private static ConversationMessage Card(ConversationQuestionSet set)
        {
            return new ConversationMessage
            {
                Id = set.MessageId, ConversationId = set.ConversationId, Sequence = 1, Role = ConversationMessageRoleEnum.Assistant,
                Kind = ConversationMessageKindEnum.Question, QuestionSet = set
            };
        }

        private static void Close(TuiTestHost host, ConversationQuestionSet set)
        {
            host.Tui.Context.Events.Inject(AskFixtures.Event("question.closed", new ConversationQuestionEvent { ConversationId = set.ConversationId, QuestionSet = Copy(set, ConversationQuestionStateEnum.Dismissed) }));
        }

        private static void ConflictOpen()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.Json("POST", Path + "/answer", "{\"Error\":\"Conflict\",\"Message\":\"Ava is retired. Start a conversation with another employee.\"}", HttpStatusCode.Conflict);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            FormModal modal = Open(host);
            foreach (MultilineField field in Fields<MultilineField>(modal)) field.Value = "Keep my words";
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => modal.Error != null), "refusal shown");
            AssertEqual("Ava is retired. Start a conversation with another employee.", modal.Error, "the reason of the server");
            AssertContains("Enter Answer the question", Transcript(screen), "still open");
            AssertTrue(Fields<MultilineField>(modal).All(f => f.Value == "Keep my words"), "draft retained");
            fx.Stub.Json("POST", Path + "/answer", ArmadaJson.Serialize(new ConversationQuestionAnswerResponse { QuestionSet = Copy(set, ConversationQuestionStateEnum.Answered) }));
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => !host.App.Modals.IsActive), "sent again");
            AssertEqual(2, fx.Stub.CountFor("POST", Path + "/answer"));
            AssertContains("Answered", Transcript(screen), "an Open copy from the read after the answer does not win");
        }

        private static void ConflictOlder()
        {
            foreach (bool dismiss in new[] { false, true })
            {
                ConversationQuestionSet set = Set();
                AskFixtures fx = Paged(set);
                fx.Stub.On("POST", Path + (dismiss ? "/dismiss" : "/answer"), _ =>
                {
                    set.State = ConversationQuestionStateEnum.Superseded;
                    return StubHttpHandler.Response(HttpStatusCode.Conflict, Closed);
                });
                using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question?question=cqs_question", fx.Stub);
                AssertTrue(host.PumpUntil(() => { host.Screen(); return ((AskScreen)host.Tui.Shell.Screen!).Transcript.SelectedKey == set.MessageId; }), "card from the older page has the focus");
                AskScreen screen = Screen(host, fx);
                AssertContains("Enter Answer the question", Transcript(screen), "open first");
                if (dismiss)
                {
                    host.Press("d");
                }
                else
                {
                    FormModal modal = Open(host);
                    foreach (MultilineField field in Fields<MultilineField>(modal)) field.Value = "Words";
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => modal.Error != null), "refusal shown");
                }

                AssertTrue(host.PumpUntil(() => Transcript(screen).Contains("Superseded")), "current state shown without an event");
            }
        }

        private static void LateRead()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            string open = Page(false, Card(set));
            string closed = Page(false, Card(Copy(set, ConversationQuestionStateEnum.Dismissed)));
            using ManualResetEventSlim release = new ManualResetEventSlim(false);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            host.SettleRequests();
            int before = fx.Stub.CountFor("POST", Reads);
            int calls = 0;
            fx.Stub.On("POST", Reads, _ =>
            {
                if (Interlocked.Increment(ref calls) > 1) return StubHttpHandler.Response(HttpStatusCode.OK, closed);
                release.Wait(20000);
                return StubHttpHandler.Response(HttpStatusCode.OK, open);
            });
            Task late = host.Tui.Ask.RefreshLatestAsync(set.ConversationId);
            try
            {
                AssertTrue(host.PumpUntil(() => Volatile.Read(ref calls) == 1), "the first read is held");
                Close(host, set);
                AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", Reads) >= before + 2 && Transcript(screen).Contains("Dismissed")), "closed by the event and a second read");
                AssertFalse(late.IsCompleted, "the first read is still held");
            }
            finally
            {
                release.Set();
            }

            AssertTrue(host.PumpUntil(() => late.IsCompleted), "the late read is applied");
            AssertContains("Dismissed", Transcript(screen), "the card stays closed");
            AssertFalse(Transcript(screen).Contains("Enter Answer the question"), "no way to answer");
            host.Tui.Context.Events.Inject(AskFixtures.Event("question.asked", new ConversationQuestionEvent { ConversationId = set.ConversationId, QuestionSet = set }));
            host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.message", new ConversationMessageEvent { ConversationId = set.ConversationId, Message = Card(set) }));
            host.SettleRequests();
            AssertContains("Dismissed", Transcript(screen), "a late Open event does not open it either");
            fx.Stub.On("POST", Reads, _ => StubHttpHandler.Response(HttpStatusCode.OK, open));
            host.Tui.Ask.LoadConversation(set.ConversationId, true);
            host.SettleRequests();
            AssertContains("Dismissed", Transcript(screen), "nor does a full load");
        }

        private static void LateOlderPage()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Paged(set);
            string open = Page(false, Card(set));
            string newest = Page(true, Newer());
            int older = 0;
            using ManualResetEventSlim release = new ManualResetEventSlim(false);
            fx.Stub.On("POST", Reads, body =>
            {
                if (!ReadsOlder(body)) return StubHttpHandler.Response(HttpStatusCode.OK, newest);
                Interlocked.Increment(ref older);
                release.Wait(20000);
                return StubHttpHandler.Response(HttpStatusCode.OK, open);
            });
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            try
            {
                AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.HasMore), "newest page loaded");
                AssertTrue(host.Tui.Ask.LoadOlder(), "older page asked for");
                AssertTrue(host.PumpUntil(() => Volatile.Read(ref older) == 1), "older page held");
                Close(host, set);
                AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.IsQuestionSetClosed(set.Id)), "closed before its card is loaded");
            }
            finally
            {
                release.Set();
            }

            AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
            AssertTrue(host.PumpUntil(() => Transcript(screen).Contains("Pick targets")), "card loaded");
            AssertContains("Dismissed", Transcript(screen), "closed card");
            AssertFalse(Transcript(screen).Contains("Enter Answer the question"), "read-only");
        }

        private static void OlderFailure()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Paged(set);
            string open = Page(false, Card(set));
            string newest = Page(true, Newer());
            int older = 0;
            bool down = true;
            fx.Stub.On("POST", Reads, body =>
            {
                if (!ReadsOlder(body)) return StubHttpHandler.Response(HttpStatusCode.OK, newest);
                Interlocked.Increment(ref older);
                return Volatile.Read(ref down) ? StubHttpHandler.Response(HttpStatusCode.InternalServerError, "{\"Message\":\"Store is down\"}") : StubHttpHandler.Response(HttpStatusCode.OK, open);
            });
            string link = "/conversations/ath_question?question=cqs_question";
            using TuiTestHost host = TuiCase.SignedIn(100, 35, link, fx.Stub);
            AssertTrue(host.PumpUntil(() => { host.Screen(); return host.Tui.Ask.OlderFailed; }), "the older page failed");
            int settled = Volatile.Read(ref older);
            AssertTrue(settled >= 1, "capture sees the failed request");
            AssertContains("Store is down", host.Screen(), "the error is shown");
            for (int frame = 0; frame < 60; frame++)
            {
                host.Screen();
                host.PumpUntil(() => false, 10);
            }

            AssertEqual(settled, Volatile.Read(ref older), "drawing asks for nothing more");

            // A person asks again and it fails again: one request.
            AssertTrue(host.Tui.Ask.LoadOlder(), "a person can retry");
            AssertTrue(host.PumpUntil(() => { host.Screen(); return host.Tui.Ask.OlderFailed && !host.Tui.Ask.LoadingOlder; }), "failed again");
            for (int frame = 0; frame < 20; frame++)
            {
                host.Screen();
                host.PumpUntil(() => false, 10);
            }

            AssertEqual(settled + 1, Volatile.Read(ref older), "one request for one retry");

            // Following the link again tries again, and the card takes the focus.
            Volatile.Write(ref down, false);
            host.Tui.Context.Navigate("/inbox");
            AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is Armada.Tui.Screens.Operations.InboxScreen), "left the conversation");
            host.Tui.Context.Navigate(link);
            AssertTrue(host.PumpUntil(() => { host.Screen(); return (host.Tui.Shell.Screen as AskScreen)?.Transcript.SelectedKey == set.MessageId; }), "card focused after the retry");
            AssertFalse(host.Tui.Ask.OlderFailed, "the failure is over");
        }

        private static void OlderRetryKey()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Paged(set);
            string open = Page(false, Card(set));
            string newest = Page(true, Newer());
            int older = 0;
            bool down = true;
            fx.Stub.On("POST", Reads, body =>
            {
                if (!ReadsOlder(body)) return StubHttpHandler.Response(HttpStatusCode.OK, newest);
                Interlocked.Increment(ref older);
                return Volatile.Read(ref down) ? StubHttpHandler.Response(HttpStatusCode.InternalServerError, "{\"Message\":\"Store is down\"}") : StubHttpHandler.Response(HttpStatusCode.OK, open);
            });
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question?question=cqs_question", fx.Stub);
            AssertTrue(host.PumpUntil(() => { host.Screen(); return host.Tui.Ask.OlderFailed; }), "the older page failed");
            int failed = Volatile.Read(ref older);
            AssertTrue(failed >= 1, "capture sees the failed request");
            AssertTrue(host.App.Modals.IsActive, "the error is shown");
            host.Press("enter");
            AssertTrue(host.PumpUntil(() => !host.App.Modals.IsActive), "one error to close");
            AssertContains("Load earlier messages", host.Screen(), "the retry is offered");
            Volatile.Write(ref down, false);
            AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
            screen.Scope.Focus(screen.Transcript);
            host.Press("up").Press("up");
            AssertEqual("older", screen.Transcript.SelectedKey, "the row is reached with the arrow keys");
            AssertEqual(failed, Volatile.Read(ref older), "moving there asks for nothing");
            host.Press("enter");
            AssertTrue(host.PumpUntil(() => { host.Screen(); return screen.Transcript.SelectedKey == set.MessageId; }), "the card is loaded and focused");
            AssertEqual(failed + 1, Volatile.Read(ref older), "one request for the retry");
            Open(host);
        }

        private static void DismissConflictOpen()
        {
            ConversationQuestionSet set = Set();
            AskFixtures fx = Fixture(set);
            fx.Stub.Json("POST", Path + "/dismiss", "{\"Error\":\"Conflict\",\"Message\":\"Not possible right now.\"}", HttpStatusCode.Conflict);
            using TuiTestHost host = TuiCase.SignedIn(100, 35, "/conversations/ath_question", fx.Stub);
            AskScreen screen = Screen(host, fx);
            host.Press("d");
            AssertTrue(host.PumpUntil(() => host.Screen().Contains("Not possible right now.")), "the reason of the server");
            host.SettleRequests();
            AssertEqual(1, fx.Stub.CountFor("POST", Path + "/dismiss"));
            AssertContains("Enter Answer the question", Transcript(screen), "still open");
            Open(host);
        }
    }
}
