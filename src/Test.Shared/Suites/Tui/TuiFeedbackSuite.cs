namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Approvals;
    using Armada.Tui.Routing;
    using Armada.Tui.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What the Feedback and Guards screens ask of the server, driven by the keyboard only (AG-7.24).
    /// </summary>
    public sealed class TuiFeedbackSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Feedback";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI feedback, guards and budgets", cases: new List<TestCaseDescriptor>
            {
                TuiCase.Sync(Suite, "old_addresses_open_the_lists", "The short addresses of a notification open the list or the record", Addresses),
                TuiCase.Sync(Suite, "lists_ask_for_what_waits", "The lists ask for open findings, disputes and escalations, and for one lineage when a link names it", Lists),
                TuiCase.Sync(Suite, "finding_is_answered_checked_and_sent_back", "A finding is answered with a commit, accepted, and sent back with a reason", Findings),
                TuiCase.Sync(Suite, "dispute_is_decided_once", "A dispute needs a decision and a reason, and shows both sides until then and the decision after", Disputes),
                TuiCase.Sync(Suite, "escalation_is_answered_or_passed_up", "An escalation takes one of its options or words of one's own, or goes a level up", Escalations),
                TuiCase.Sync(Suite, "escalation_answer_says_what_goes_on", "The answer's toast says work goes on only when work waited for it, as the card said", EscalationToasts),
                TuiCase.Sync(Suite, "talk_and_leave_a_message", "An employee's page has Talk and Leave A Message, and each does what it says", Messages),
                TuiCase.Sync(Suite, "thread_is_answered", "A person writes into a thread, and not into a closed one", Threads),
                TuiCase.Sync(Suite, "limit_is_changed_and_taken_back", "A limit is changed, and taken back where it was set", Limits),
                TuiCase.Sync(Suite, "budget_is_set_changed_and_cleared", "A budget is set, changed and cleared", Budgets),
                TuiCase.Sync(Suite, "needs_you_answers", "Needs You answers a question, a dispute and a frozen lineage where they stand", NeedsYou),
                TuiCase.Sync(Suite, "lineage_tells_its_feedback", "A lineage shows its counters, why it is frozen, its findings and who decided", Lineage),
                TuiCase.Sync(Suite, "mission_names_its_findings", "A mission page names what reviewers found in it and opens it", MissionFindings)
            });
        }

        private static void Addresses()
        {
            using TuiTestHost host = TuiCase.SignedIn(120, 40, "/server?tab=guards", TuiFeedbackFixtures.Server());
            foreach (string[] pair in new[]
            {
                new[] { "/findings", "What reviewers found wrong" }, new[] { "/disputes", "two employees do not agree" }, new[] { "/disputes/fnd_2", "Reviewer says" }, new[] { "/escalations", "Questions employees passed up" },
                new[] { "/escalations/esc_1", "Waits for an answer" }, new[] { "/consults", "Questions employees asked each other" }, new[] { "/consults/cns_1", "v1.7.0" }, new[] { "/message-threads", "What employees and people wrote" },
                new[] { "/message-threads/mth_1", "moved to port 5544" }, new[] { FeedbackLinks.GuardsPath, "Work from one request" }, new[] { FeedbackLinks.BudgetsPath, "The team of Lead" }, new[] { FeedbackLinks.Trips("lin_1"), "has caused 200 missions" }
            })
            {
                host.Tui.Context.Navigate(pair[0]);
                AssertTrue(host.WaitForText(pair[1]), pair[0] + "\n" + host.Screen());
            }
        }

        private static void MissionFindings()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            stub.Json("GET", "/api/v1/missions/msn_1", "{\"Id\":\"msn_1\",\"Title\":\"Wire the gate\",\"Status\":\"Complete\",\"VesselId\":\"vsl_demo\",\"LineageId\":\"lin_1\",\"CreatedUtc\":\"2026-12-01T09:00:00Z\",\"LastUpdateUtc\":\"2026-12-01T09:00:00Z\"}");
            using TuiTestHost host = TuiCase.SignedIn(160, 60, "/missions/msn_1", stub);
            AssertTrue(host.WaitForText("What reviewers found"), host.Screen());
            AssertEqual("msn_1", stub.LastBody<FindingEnumerateRequest>("POST", "/api/v1/findings/enumerate").MissionId, "this mission's findings");
            TuiCase.Contains(host.Screen(), "Press F to open them.", "how to open them");
            host.Press("F");
            AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path.Contains("/missions")), "the findings of its lineage");
            AssertTrue(host.PumpUntil(() => stub.LastBody<FindingEnumerateRequest>("POST", "/api/v1/findings/enumerate").LineageId == "lin_1"), "asked by lineage");
        }

        private static void Lists()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions?tab=feedback", stub);
            host.SettleRequests();
            AssertTrue(stub.LastBody<FindingEnumerateRequest>("POST", "/api/v1/findings/enumerate").UnsettledOnly, "findings that are not settled");
            Go(host, FeedbackLinks.Feedback("disputes", null, null));
            AssertEqual("Open", stub.LastBody<DisputeEnumerateRequest>("POST", "/api/v1/disputes/enumerate").Status, "open disputes");
            Go(host, FeedbackLinks.Feedback("escalations", null, null));
            AssertEqual("Open", stub.LastBody<EscalationEnumerateRequest>("POST", "/api/v1/escalations/enumerate").Status, "open escalations");
            AssertTrue(host.PumpUntil(() => !host.Screen().Contains("emp_lead", StringComparison.Ordinal)), "names replace ids when they arrive\n" + host.Screen());
            Go(host, FeedbackLinks.Feedback("findings", "lin_1", null));
            FindingEnumerateRequest asked = stub.LastBody<FindingEnumerateRequest>("POST", "/api/v1/findings/enumerate");
            AssertEqual("lin_1", asked.LineageId, "findings of the lineage");
            AssertFalse(asked.UnsettledOnly, "a link to a lineage shows the settled ones too");
            Go(host, FeedbackLinks.Trips("lin_1"));
            AssertEqual("lin_1", stub.LastBody<GuardEventEnumerateRequest>("POST", "/api/v1/guards/events/enumerate").LineageId, "trips of the lineage");
        }

        private static void Findings()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(80, 24, "/findings/fnd_1", stub);
            host.SettleRequests();
            Form(host, "a");
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Enter the commit that fixes it."), "a fix names its commit\n" + host.Screen());
            host.Press("tab").Type("4cc08fb13");
            Submit(host, stub, "/api/v1/findings/fnd_1/dispose");
            FindingDisposeRequest fixedBy = stub.LastBody<FindingDisposeRequest>("POST", "/api/v1/findings/fnd_1/dispose");
            AssertEqual(FindingDispositionEnum.Fixed, fixedBy.Disposition, "outcome");
            AssertEqual("4cc08fb13", fixedBy.CommitHash, "commit");

            TuiFeedbackFixtures.Add(stub, TuiFeedbackFixtures.Finding(FindingStateEnum.Answered));
            Reopen(host, "/findings/fnd_1");
            host.Press("down").Press("end").Pump();
            for (int i = 0; i < 20 && !host.Screen().Contains("4cc08fb13", StringComparison.Ordinal); i++) host.Press("down");
            TuiCase.Contains(host.Screen(), "4cc08fb13", "the answer names the commit");
            Form(host, "v");
            host.Type("Read the commit.");
            Submit(host, stub, "/api/v1/findings/fnd_1/verify");
            AssertEqual("Read the commit.", stub.LastBody<FindingVerifyRequest>("POST", "/api/v1/findings/fnd_1/verify").Evidence, "evidence");
            Reopen(host, "/findings/fnd_1");
            Form(host, "o");
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Say what is still wrong."), "sending back needs a reason");
            host.Type("The test is missing.");
            Submit(host, stub, "/api/v1/findings/fnd_1/reopen");
        }

        private static void Disputes()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(120, 40, "/findings/fnd_2", stub);
            AssertTrue(host.WaitForText("Builder says"), "both sides\n" + host.Screen());
            Form(host, "d");
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Choose a decision."), "no decision is chosen for the person");
            host.Press("enter").Pump();
            host.Press("down").Press("down").Press("down").Press("enter");
            AssertTrue(host.WaitForText("Change the specification"), "chosen\n" + host.Screen());
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top is Armada.Tui.Screens.Kit.FormModal), "the list closed\n" + host.App.Modals.Top);
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Say why. Both employees read it."), "a decision has a reason\n" + host.Screen());
            host.Press("tab").Type("One second was a guess.");
            stub.Json("GET", "/api/v1/disputes/fnd_2", ArmadaJson.Serialize(TuiFeedbackFixtures.Dispute(true)));
            Submit(host, stub, "/api/v1/disputes/fnd_2/decide");
            DisputeDecisionRequest request = stub.LastBody<DisputeDecisionRequest>("POST", "/api/v1/disputes/fnd_2/decide");
            AssertEqual(DisputeDecisionEnum.AmendSpecification, request.Decision, "decision");
            AssertEqual("One second was a guess.", request.Reason, "reason");
            Reopen(host, "/findings/fnd_2");
            AssertTrue(host.PumpUntil(() => host.Screen().Contains("One second was a guess. Spread the retries.", StringComparison.Ordinal)), "why it was decided\n" + host.Screen());
            TuiCase.Contains(host.Screen(), "Decided by", "who decided");
            TuiCase.NotContains(host.Screen(), "[ Decide", "it is decided once");
        }

        private static void EscalationToasts()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using (TuiTestHost host = TuiCase.SignedIn(100, 30, "/escalations/esc_1", stub))
            {
                host.SettleRequests();
                Form(host, "a");
                Submit(host, stub, "/api/v1/escalations/esc_1/answer");
                AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Success, "Answered. The work that waited goes on.")), "blocking: the work goes on\n" + host.Screen());
            }

            EscalationDetail detail = TuiFeedbackFixtures.EscalationDetail();
            detail.Escalation.Blocking = false;
            stub = TuiFeedbackFixtures.Server();
            stub.Json("GET", "/api/v1/escalations/esc_1", ArmadaJson.Serialize(detail));
            using (TuiTestHost host = TuiCase.SignedIn(100, 30, "/escalations/esc_1", stub))
            {
                host.SettleRequests();
                Form(host, "a");
                Submit(host, stub, "/api/v1/escalations/esc_1/answer");
                AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Success, "Answered.")), "a toast\n" + host.Screen());
                AssertFalse(TuiToasts.Has(host, NotificationSeverityEnum.Success, "goes on"), "no work waited, so none goes on");
            }
        }

        private static void Escalations()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            Escalation held = TuiFeedbackFixtures.Escalation();
            held.HolderEmployeeId = "emp_lead";
            using TuiTestHost host = TuiCase.SignedIn(80, 24, "/escalations/esc_1", stub);
            host.SettleRequests();
            TuiCase.NotContains(host.Screen(), "[ Pass Up", "nobody is above a person");
            Form(host, "a");
            Submit(host, stub, "/api/v1/escalations/esc_1/answer");
            AssertEqual(1, stub.LastBody<EscalationAnswerRequest>("POST", "/api/v1/escalations/esc_1/answer").Option, "the recommended option is chosen at the start");

            EscalationDetail detail = TuiFeedbackFixtures.EscalationDetail();
            detail.Escalation = held;
            stub.Json("GET", "/api/v1/escalations/esc_1", ArmadaJson.Serialize(detail));
            Reopen(host, "/escalations/esc_1");
            Form(host, "u");
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Say why. Whoever answers next reads it."), "passing up needs a reason");
            host.Type("Not mine to decide.");
            Submit(host, stub, "/api/v1/escalations/esc_1/pass-up");
            AssertEqual("Not mine to decide.", stub.LastBody<EscalationPassUpRequest>("POST", "/api/v1/escalations/esc_1/pass-up").Reason, "reason");
        }

        private static void Messages()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(120, 40, "/employees/emp_builder", stub);
            AssertTrue(host.WaitForText("[ Talk k ]"), "Talk\n" + host.Screen());
            TuiCase.Contains(host.Screen(), "[ Leave A Message m ]", "Leave A Message");
            Form(host, "m");
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Enter a subject."), "a message has a subject");
            host.Type("Release").Press("tab").Type("Please wait with the release.");
            Submit(host, stub, "/api/v1/messages");
            MessageSendRequest sent = stub.LastBody<MessageSendRequest>("POST", "/api/v1/messages");
            AssertEqual("emp_builder", sent.To?.Single(), "to the employee");
            AssertEqual("Please wait with the release.", sent.Body, "body");
            AssertEqual(InboxUrgencyEnum.Normal, sent.Urgency, "not urgent by itself");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/conversations"), "a message opens no conversation");

            host.Press("k");
            AssertTrue(host.PumpUntil(() => stub.Saw("POST", "/api/v1/conversations")), "Talk opens a conversation");
            AssertEqual("emp_builder", stub.LastBody<ConversationCreateRequest>("POST", "/api/v1/conversations").EmployeeId, "with the employee");
        }

        private static void Threads()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(80, 24, "/message-threads/mth_1", stub);
            host.SettleRequests();
            TuiCase.Contains(host.Screen(), "not read yet", "who has not read it");
            Form(host, "w");
            host.Type("Thank you both.");
            Submit(host, stub, "/api/v1/messages");
            AssertEqual("mth_1", stub.LastBody<MessageSendRequest>("POST", "/api/v1/messages").MessageThreadId, "into the thread");
            stub.Json("GET", "/api/v1/message-threads/mth_1", ArmadaJson.Serialize(TuiFeedbackFixtures.ThreadDetail(MessageThreadStateEnum.Closed)));
            Reopen(host, "/message-threads/mth_1");
            AssertTrue(host.WaitForText("Nobody can write here any more"), "a closed thread says so\n" + host.Screen());
            TuiCase.NotContains(host.Screen(), "[ Write", "and takes nothing");
        }

        private static void Limits()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(80, 24, "/server?tab=guards&view=limits", stub);
            AssertTrue(host.WaitForText("Work from one request"), "limits");
            Form(host, "e");
            host.Press("end").Press("backspace").Press("backspace").Press("backspace").Type("300");
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => stub.Saw("PUT", "/api/v1/guards")), "set\n" + host.Screen());
            GuardSetRequest request = stub.LastBody<GuardSetRequest>("PUT", "/api/v1/guards");
            AssertEqual("lineageWork", request.Setting, "setting");
            AssertEqual(300L, request.Limit, "limit");
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top == null), "closed");
            host.SettleRequests();
            Form(host, "x");
            host.Press("y");
            AssertTrue(host.PumpUntil(() => stub.Saw("DELETE", "/api/v1/guards/lineageWork")), "taken back\n" + host.Screen());
        }

        private static void Budgets()
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(80, 24, FeedbackLinks.BudgetsPath, stub);
            AssertTrue(host.WaitForText("The team of Lead"), "budgets");
            Form(host, "n");
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Enter an amount above zero."), "a budget has an amount");
            host.Press("tab").Press("tab").Type("250000");
            Submit(host, stub, "/api/v1/budgets");
            BudgetRequest request = stub.LastBody<BudgetRequest>("POST", "/api/v1/budgets");
            AssertEqual(250000m, request.Limit, "limit");
            AssertEqual(BudgetActionEnum.Warn, request.Action, "a new budget tells and stops nothing");
            Form(host, "e");
            host.Press("end").Type("0");
            Submit(host, stub, "/api/v1/budgets", 2);
            request = stub.LastBody<BudgetRequest>("POST", "/api/v1/budgets");
            AssertEqual(50000000m, request.Limit, "new limit");
            AssertEqual("emp_lead", request.ScopeId, "of the same team");
            Form(host, "x");
            TuiCase.Contains(host.Screen(), "stays frozen until you release it", "clearing releases nothing");
            host.Press("y");
            AssertTrue(host.PumpUntil(() => stub.Saw("DELETE", "/api/v1/budgets/bdg_1")), "cleared\n" + host.Screen());
        }

        private static void NeedsYou()
        {
            InboxItem frozen = TuiFeedbackFixtures.Frozen();
            AssertEqual("alc", String.Concat(FeedbackApprovals.Keys(frozen).Select(k => k.Key)), "keys of frozen work");
            frozen.Options = new List<string> { "release" };
            AssertEqual("a", String.Concat(FeedbackApprovals.Keys(frozen).Select(k => k.Key)), "only what the server offers");
            AssertEqual("/lineages/lin_1", FeedbackApprovals.Route(frozen), "opens the lineage");
            AssertEqual("/findings/fnd_2", FeedbackApprovals.Route(TuiFeedbackFixtures.Argued()), "opens the finding");
            InboxItem budget = TuiFeedbackFixtures.Warned();
            AssertEqual("/server?tab=security&part=guards&view=budgets", FeedbackApprovals.Route(budget), "a budget of the tenant opens the budgets");
            budget.Href = "/employees/emp_lead";
            AssertEqual("/employees/emp_lead", FeedbackApprovals.Route(budget), "a budget of a team opens its employee");
            AssertFalse(FeedbackApprovals.Handles(new InboxItem { Kind = InboxItemKinds.Review }), "other items keep their own answers");

            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            using TuiTestHost host = TuiCase.SignedIn(80, 24, "/inbox?item=frz_1", stub);
            AssertTrue(host.WaitForText("has caused 200 missions"), "the frozen work is selected and explained\n" + host.Screen());
            Form(host, "l");
            host.Type("200").Press("ctrl+s");
            AssertTrue(host.WaitForText("Enter more than 200"), "a limit that stops at once is refused");
            host.Press("end").Type("0").Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => stub.Saw("POST", "/api/v1/inbox/frz_1/answer")), "raised\n" + host.Screen());
            InboxAnswerRequest answer = stub.LastBody<InboxAnswerRequest>("POST", "/api/v1/inbox/frz_1/answer");
            AssertEqual("raise_limit", answer.Option, "option");
            AssertEqual("2000", answer.Choice, "new limit");

            Go(host, "/inbox?item=esc_1");
            TuiCase.Contains(host.Screen(), "Enter Open the question", "Enter opens the question");
            Form(host, "a");
            Submit(host, stub, "/api/v1/escalations/esc_1/answer");
            Go(host, "/inbox?item=fnd_2");
            Form(host, "a");
            TuiCase.Contains(host.Screen(), "Decide the dispute", "a dispute is decided in Needs You");
        }

        private static void Lineage()
        {
            using TuiTestHost host = TuiCase.SignedIn(120, 60, "/lineages/lin_1", TuiFeedbackFixtures.Server());
            AssertTrue(host.WaitForText("Hop 5 of 8"), "hops\n" + host.Screen());
            host.SettleRequests();
            foreach (string text in new[] { "42 of 200 missions and answers", "One request has caused 200 missions and answers", "What reviewers found", "In dispute", "3 in all: 1 fixed, 1 rejected, 0 put off, 1 open", "What it took so far" })
            {
                TuiCase.Contains(host.Screen(), text, "lineage");
            }
        }

        private static void Go(TuiTestHost host, string path)
        {
            host.Tui.Context.Navigate(path);
            host.Pump();
            host.SettleRequests();
        }

        private static void Reopen(TuiTestHost host, string path)
        {
            Go(host, "/server?tab=guards");
            Go(host, path);
        }

        private static void Form(TuiTestHost host, string key)
        {
            host.Press(key).SettleRequests();
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top != null), key + " opens a form\n" + host.Screen());
        }

        private static void Submit(TuiTestHost host, StubHttpHandler stub, string path, int count = 1)
        {
            host.Press("ctrl+s");
            AssertTrue(host.PumpUntil(() => stub.CountFor("POST", path) == count && host.App.Modals.Top == null), path + "\n" + host.Screen());
            host.SettleRequests();
        }
    }
}
