namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client;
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
                TuiCase.Sync(Suite, "dismiss_failure", "A failed dismissal is told, leaves the card open and can be repeated", DismissFailure)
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
                return StubHttpHandler.Response(status, status == HttpStatusCode.OK ? "null" : "{\"Message\":\"Question closed or unavailable\"}");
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
                AssertContains("Superseded", Transcript(screen));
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
            AssertTrue(host.PumpUntil(() => ReferenceEquals(host.App.Modals.Top, modal)), "single choice picked");
            host.Press("tab").Type("one").Press("tab").Press("space").Press("tab").Press("space").Press("tab").Type("two").Press("tab");
            host.Press("enter").Press("down").Press("down").Press("enter");
            AssertTrue(host.PumpUntil(() => ReferenceEquals(host.App.Modals.Top, modal)), "yes or no picked");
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
    }
}
