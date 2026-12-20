namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A Monday in the terminal (AG-11.11): several items take one answer in one command, and an escalation lists the
    /// choices that --choice takes.
    /// </summary>
    public sealed class ClientInboxCliSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.InboxCli";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Needs You in the CLI", cases: new List<TestCaseDescriptor>
            {
                Case("several_at_once", "inbox answer takes several IDs separated by commas, answers each, and names the one that was refused", SeveralAsync),
                Case("escalation_choices", "An escalation in the list shows its numbered choices with the recommended one", ChoicesAsync)
            });
        }

        private static async Task SeveralAsync()
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.Json("POST", "/api/v1/inbox/msn_a/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "msn_a", Kind = InboxItemKinds.Failed, Option = "restart" }));
            stub.Json("POST", "/api/v1/inbox/msn_c/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "msn_c", Kind = InboxItemKinds.Failed, Option = "restart" }));
            stub.Json("POST", "/api/v1/inbox/msn_b/answer", "{\"Error\":\"Conflict\",\"StatusCode\":409,\"Message\":\"You already answered this.\",\"Data\":{\"Code\":\"AlreadyAnswered\"}}", HttpStatusCode.Conflict);
            using HelmStubServer server = new HelmStubServer(stub);

            HelmCliRun run = await server.RunAsync("inbox-several", "inbox", "answer", "msn_a, msn_b,msn_c,msn_a", "restart", "--reason", "Monday").ConfigureAwait(false);
            string all = run.Output + run.StandardOutput + run.StandardError;
            AssertEqual(1, run.ExitCode, "one was refused: " + all);
            foreach (string id in new[] { "msn_a", "msn_b", "msn_c" }) AssertEqual(1, stub.CountFor("POST", "/api/v1/inbox/" + id + "/answer"), id + " answered once, repeats dropped");
            AssertEqual("Monday", stub.LastBody<InboxAnswerRequest>("POST", "/api/v1/inbox/msn_c/answer").Reason, "the reason goes with each");
            AssertContains("msn_b", all, "names the one refused");
            AssertContains("already answered", all, "says why");
            AssertContains("1 of 3 were not answered", all, "counts them");

            HelmCliRun allow = await server.RunAsync("inbox-several-allow", "inbox", "answer", "aap_a,aap_b", "approve_and_allow").ConfigureAwait(false);
            AssertTrue(allow.ExitCode != 0, "allow from now on is one at a time");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/aap_a/answer"), "nothing sent");
            AssertEqual("msn_a", String.Join("|", InboxAnswerCommandIds(" msn_a ")), "one ID as before");
        }

        private static async Task ChoicesAsync()
        {
            InboxItem item = new InboxItem
            {
                Id = "esc_a", EntityId = "esc_a", Kind = InboxItemKinds.Escalation, Title = "Senior Engineer asks: Refund after 90 days?", Detail = "Choose one of its options or write an answer.",
                Options = new List<string> { "choose", "answer" },
                Escalation = new Escalation { Question = "Refund after 90 days?", Recommendation = 3, Options = new List<EscalationOption> { new EscalationOption { Label = "No" }, new EscalationOption { Label = "By bank" }, new EscalationOption { Label = "As credit" } } }
            };
            StubHttpHandler stub = new StubHttpHandler();
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { item }));
            using HelmStubServer server = new HelmStubServer(stub);
            string shown = await server.FitsAsync("inbox-escalation", "inbox").ConfigureAwait(false);
            AssertContains("--choice 1: No", shown, "first choice");
            AssertContains("--choice 3: As", shown, "last choice");
            AssertContains("(recommended)", shown, "the recommended one");
        }

        private static List<string> InboxAnswerCommandIds(string text)
        {
            return Armada.Helm.Commands.InboxAnswerCommand.SplitIds(text);
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> run)
        {
            return new TestCaseDescriptor(suiteId: Suite, caseId: id, displayName: name, executeAsync: async ct => await run().ConfigureAwait(false));
        }
    }
}
