namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A Monday in the terminal (AG-11.11): several items take one answer in one command, an escalation lists the
    /// choices that --choice takes, and an item that changed after armada inbox listed it is not answered by default.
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
                Case("escalation_choices", "An escalation in the list shows its numbered choices with the recommended one", ChoicesAsync),
                Case("grouped_by_tier", "armada inbox groups what waits as Needs You does: decisions, then problems, then notices, and its help names --critical and --snoozed", TiersAsync),
                Case("answered_elsewhere", "inbox answer of an item answered on another device says so, and sends nothing that would ask for the password", AnsweredElsewhereAsync),
                Case("changed_since_listed", "inbox answer refuses an item that changed since armada inbox listed it or that was never listed, sends the asked time it listed, and --current answers it as it reads now", ChangedAsync),
                Case("proposal_arguments_changed", "inbox answer refuses a proposal whose arguments changed since armada inbox listed it, though its title is the same, and sends the basis it read with an approval", ArgumentsChangedAsync)
            });
        }

        private static async Task SeveralAsync()
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { Failed("msn_a"), Failed("msn_b"), Failed("msn_c") }));
            stub.Json("POST", "/api/v1/inbox/msn_a/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "msn_a", Kind = InboxItemKinds.Failed, Option = "restart" }));
            stub.Json("POST", "/api/v1/inbox/msn_c/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "msn_c", Kind = InboxItemKinds.Failed, Option = "restart" }));
            stub.Json("POST", "/api/v1/inbox/msn_b/answer", "{\"Error\":\"Conflict\",\"StatusCode\":409,\"Message\":\"You already answered this.\",\"Data\":{\"Code\":\"AlreadyAnswered\"}}", HttpStatusCode.Conflict);
            using HelmStubServer server = new HelmStubServer(stub);
            await server.FitsAsync("inbox-several-list", "inbox").ConfigureAwait(false);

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

        private static async Task ChangedAsync()
        {
            DateTime asked = new DateTime(2026, 12, 19, 9, 30, 15, DateTimeKind.Utc).AddTicks(1234567);
            InboxItem review = new InboxItem { Id = "msn_r", EntityId = "msn_r", Kind = InboxItemKinds.Review, Title = "Review: Add the export", Detail = "The judge passed it.", Options = new List<string> { "approve", "deny" }, WaitingSinceUtc = asked };
            InboxItem other = new InboxItem { Id = "msn_u", EntityId = "msn_u", Kind = InboxItemKinds.Failed, Title = "Failed: Fix the import", Detail = "It stopped.", Options = new List<string> { "restart" }, WaitingSinceUtc = asked };
            StubHttpHandler stub = new StubHttpHandler();
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { review }));
            stub.Json("POST", "/api/v1/inbox/msn_r/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "msn_r", Kind = InboxItemKinds.Review, Option = "approve" }));
            stub.Json("POST", "/api/v1/inbox/msn_u/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "msn_u", Kind = InboxItemKinds.Failed, Option = "restart" }));
            using HelmStubServer server = new HelmStubServer(stub);

            string shown = await server.FitsAsync("inbox-asked", "inbox").ConfigureAwait(false);
            AssertContains("09:30:15 UTC", shown, "the list shows when each item was asked");
            AssertContains("asked 2026-12-19", shown, "the list shows when each item was asked");

            // The stage ran again after the list: the same ID now asks about another result.
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { Changed(review, asked.AddMinutes(5)), other }));
            HelmCliRun stale = await server.RunAsync("inbox-stale", "inbox", "answer", "msn_r", "approve").ConfigureAwait(false);
            string said = stale.Output + stale.StandardOutput + stale.StandardError;
            AssertEqual(1, stale.ExitCode, "refused: " + said);
            AssertContains("changed since armada inbox listed it", said, "says why");
            AssertContains("--current", said, "and how to answer anyway");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/msn_r/answer"), "nothing was sent");

            HelmCliRun unlisted = await server.RunAsync("inbox-unlisted", "inbox", "answer", "msn_u", "restart").ConfigureAwait(false);
            AssertEqual(1, unlisted.ExitCode, "an item never listed here is refused too");
            AssertContains("has not listed msn_u", unlisted.Output + unlisted.StandardOutput + unlisted.StandardError, "says so");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/msn_u/answer"), "nothing was sent for it");

            HelmCliRun several = await server.RunAsync("inbox-stale-several", "inbox", "answer", "msn_r,msn_u", "restart").ConfigureAwait(false);
            AssertEqual(1, several.ExitCode, "several are checked one by one");
            AssertContains("2 of 2 were not answered", several.Output + several.StandardOutput + several.StandardError, "and counted");

            HelmCliRun current = await server.RunAsync("inbox-current", "inbox", "answer", "msn_r", "approve", "--current").ConfigureAwait(false);
            AssertEqual(0, current.ExitCode, "--current answers it as it reads now: " + current.Output + current.StandardError);
            AssertEqual(asked.AddMinutes(5), stub.LastBody<InboxAnswerRequest>("POST", "/api/v1/inbox/msn_r/answer").SeenUtc, "for the question it asks now, so the Admiral still refuses an older one");

            // Listed again, it is answered without anything else, for the asked time the list showed.
            await server.RunAsync("inbox-again", "inbox").ConfigureAwait(false);
            HelmCliRun listed = await server.RunAsync("inbox-listed", "inbox", "answer", "msn_u", "restart").ConfigureAwait(false);
            AssertEqual(0, listed.ExitCode, "answered once listed: " + listed.Output + listed.StandardError);
            AssertEqual(asked, stub.LastBody<InboxAnswerRequest>("POST", "/api/v1/inbox/msn_u/answer").SeenUtc, "with the asked time of the list");

            HelmCliRun both = await server.RunAsync("inbox-both", "inbox", "answer", "msn_u", "restart", "--current", "--seen", "2026-12-19T09:30:15Z").ConfigureAwait(false);
            AssertTrue(both.ExitCode != 0, "--current and --seen together are refused");
        }

        private static async Task ArgumentsChangedAsync()
        {
            DateTime asked = new DateTime(2026, 12, 19, 9, 30, 0, DateTimeKind.Utc);
            InboxItem hire = new InboxItem { Id = "aap_h", EntityId = "aap_h", Kind = InboxItemKinds.Proposal, Title = "Hire Accessibility Tester", Detail = "", Options = new List<string> { "approve", "deny" }, WaitingSinceUtc = asked, ArgumentsBasis = "0A1B2C3D4E5F6071" };
            StubHttpHandler stub = new StubHttpHandler();
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { hire }));
            stub.Json("POST", "/api/v1/inbox/aap_h/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "aap_h", Kind = InboxItemKinds.Proposal, Option = "approve" }));
            using HelmStubServer server = new HelmStubServer(stub);
            await server.RunAsync("prop-list", "inbox").ConfigureAwait(false);

            // Another device edited the hire: the title reads the same, the arguments do not.
            InboxItem edited = new InboxItem { Id = hire.Id, EntityId = hire.EntityId, Kind = hire.Kind, Title = hire.Title, Detail = hire.Detail, Options = hire.Options, WaitingSinceUtc = asked, ArgumentsBasis = "FFEEDDCCBBAA9988" };
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { edited }));
            HelmCliRun stale = await server.RunAsync("prop-stale", "inbox", "answer", "aap_h", "approve").ConfigureAwait(false);
            string said = stale.Output + stale.StandardOutput + stale.StandardError;
            AssertEqual(1, stale.ExitCode, "refused: " + said);
            AssertContains("changed since armada inbox listed it", said, "says why");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/aap_h/answer"), "nothing was sent");

            HelmCliRun current = await server.RunAsync("prop-current", "inbox", "answer", "aap_h", "approve", "--current").ConfigureAwait(false);
            AssertEqual(0, current.ExitCode, "--current answers it as it reads now: " + current.Output + current.StandardError);
            AssertEqual("FFEEDDCCBBAA9988", stub.LastBody<InboxAnswerRequest>("POST", "/api/v1/inbox/aap_h/answer").ArgumentsBasis, "with the basis it read, so a later change is refused by the Admiral");
        }

        private static async Task TiersAsync()
        {
            InboxItem key = new InboxItem { Id = "sec_k", EntityId = "sec_k", Kind = InboxItemKinds.KeyExpiry, Tier = InboxTierEnum.Decision, Severity = InboxSeverityEnum.Info, Title = "Registry key npm expires", Detail = "Replace it.", WaitingSinceUtc = new DateTime(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc) };
            InboxItem landing = new InboxItem { Id = "msn_l", EntityId = "msn_l", Kind = InboxItemKinds.LandingFailed, Tier = InboxTierEnum.Problem, Severity = InboxSeverityEnum.Critical, Title = "Landing failed: Ship it", Detail = "Conflict.", Options = new List<string> { "retry" }, WaitingSinceUtc = new DateTime(2026, 12, 19, 8, 0, 0, DateTimeKind.Utc) };
            InboxItem alert = new InboxItem { Id = "mal_a", EntityId = "mal_a", Kind = InboxItemKinds.ModelAlert, Tier = InboxTierEnum.Notice, Severity = InboxSeverityEnum.Info, Title = "Model alert: first pass 40%", Detail = "Advisory.", WaitingSinceUtc = new DateTime(2026, 12, 18, 8, 0, 0, DateTimeKind.Utc) };
            StubHttpHandler stub = new StubHttpHandler();
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { alert, landing, key }));
            using HelmStubServer server = new HelmStubServer(stub);
            HelmCliRun run = await server.RunAsync("inbox-tiers", "inbox").ConfigureAwait(false);
            string shown = run.Output + run.StandardOutput;
            int decisions = shown.IndexOf("Waiting for your approval (1)", StringComparison.Ordinal);
            int problems = shown.IndexOf("Needs intervention (1)", StringComparison.Ordinal);
            int notices = shown.IndexOf("Good to know (1)", StringComparison.Ordinal);
            AssertTrue(decisions >= 0 && problems > decisions && notices > problems, "three groups in order: " + shown);
            AssertTrue(shown.IndexOf("Registry key npm", StringComparison.Ordinal) < problems, "a key that stops a release is a decision, though its severity is Info");
            AssertTrue(shown.IndexOf("Landing failed", StringComparison.Ordinal) > problems && shown.IndexOf("Landing failed", StringComparison.Ordinal) < notices, "the critical landing is a problem");

            HelmCliRun help = await HelmCliHarness.RunHandledAsync(new[] { "inbox", "--help" }).ConfigureAwait(false);
            string helped = help.Output + help.StandardOutput;
            AssertContains("--critical", helped, "help names --critical");
            AssertContains("--snoozed", helped, "help names --snoozed");
        }

        private static async Task AnsweredElsewhereAsync()
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.Page("/api/v1/inbox/enumerate", ArmadaJson.Serialize(new List<InboxItem> { Failed("msn_a") }));
            stub.Json("GET", "/api/v1/inbox/esc_gone", "{\"Error\":\"Conflict\",\"StatusCode\":409,\"Message\":\"You already answered this on 2026-12-22 16:16 UTC: Yes, as store credit.\",\"Data\":{\"Code\":\"AlreadyAnswered\"}}", HttpStatusCode.Conflict);
            stub.Json("POST", "/api/v1/inbox/esc_gone/answer", "{\"Error\":\"Forbidden\",\"StatusCode\":403,\"Message\":\"Confirm your password.\",\"Data\":{\"Code\":\"ElevationRequired\"}}", HttpStatusCode.Forbidden);
            stub.Json("POST", "/api/v1/inbox/msn_a/answer", ArmadaJson.Serialize(new InboxAnswer { ItemId = "msn_a", Kind = InboxItemKinds.Failed, Option = "restart" }));
            using HelmStubServer server = new HelmStubServer(stub);
            await server.RunAsync("inbox-gone-list", "inbox").ConfigureAwait(false);

            HelmCliRun one = await server.RunAsync("inbox-gone", "inbox", "answer", "esc_gone", "choose", "--choice", "3").ConfigureAwait(false);
            string said = one.Output + one.StandardOutput + one.StandardError;
            AssertEqual(1, one.ExitCode, "not answered: " + said);
            AssertContains("already answered this on 2026-12-22", said, "says who answered and when");
            AssertFalse(said.Contains("password", StringComparison.OrdinalIgnoreCase), "does not ask for the password first: " + said);
            AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/esc_gone/answer"), "nothing was sent");

            HelmCliRun several = await server.RunAsync("inbox-gone-several", "inbox", "answer", "msn_a,esc_gone", "restart").ConfigureAwait(false);
            string both = several.Output + several.StandardOutput + several.StandardError;
            AssertEqual(1, several.ExitCode, "one was not answered: " + both);
            AssertContains("already answered", both, "says so for the one answered elsewhere");
            AssertEqual(1, stub.CountFor("POST", "/api/v1/inbox/msn_a/answer"), "the other is answered");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/esc_gone/answer"), "nothing sent for it");
        }

        private static InboxItem Failed(string id)
        {
            return new InboxItem { Id = id, EntityId = id, Kind = InboxItemKinds.Failed, Title = "Failed: " + id, Detail = "It stopped.", Options = new List<string> { "restart" }, WaitingSinceUtc = new DateTime(2026, 12, 19, 8, 0, 0, DateTimeKind.Utc) };
        }

        private static InboxItem Changed(InboxItem item, DateTime askedAgain)
        {
            return new InboxItem { Id = item.Id, EntityId = item.EntityId, Kind = item.Kind, Title = item.Title, Detail = "The judge passed the second result.", Options = item.Options, WaitingSinceUtc = askedAgain };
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
