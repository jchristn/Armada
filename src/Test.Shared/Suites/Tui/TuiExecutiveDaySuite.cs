namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What an executive tells and holds in the TUI (AG-5.23): the brief and its figures, its desk, what others sent it, its
    /// notes, and how the person is reached.
    /// </summary>
    public sealed class TuiExecutiveDaySuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.ExecutiveDay";
        private const string Preferences = "/api/v1/inbox/preferences";
        private const string Endpoint = "/api/v1/notification-endpoints/nep_1";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "brief_figures_open_their_source", "The newest brief reads as text for its owner; each figure opens the records it counted", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=reports");
                AssertTrue(host.WaitForText("Nightly build red"), "listed\n" + host.Screen());
                host.Press("b");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is ReportScreen s && s.Entity != null), "the brief\n" + host.Screen());
                AssertTrue(host.WaitForText("had it green again before six"), "text\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Release on Thursday", "what needs a decision");
                TuiCase.NotContains(host.Screen(), "acts_without_asking", "no inner names");
                host.Press("f");
                AssertTrue(host.WaitForText("Done without asking you"), "figures\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "as the writer gave it", "a figure Armada did not count says so");
                host.Press("enter");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/audit/agents/enumerate") > 0), "opens the acts\n" + host.Screen());
                AgentActQuery asked = stub.LastBody<AgentActQuery>("POST", "/api/v1/audit/agents/enumerate");
                AssertEqual(AgentActDecisionEnum.Allowed, asked.Decision, "only those done without asking");
                AssertTrue(asked.CreatedAfter.HasValue, "since the last brief");
                AssertTrue(host.WaitForText("Only what was done since"), "the list says so\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "desk", "The desk shows its health with the reason, its team and what waits, and opens them", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(), "/employees/emp_ada?tab=desk");
                AssertTrue(host.WaitForText("One escalation waits."), "reason\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Reviewing the checkout fix", "team");
                TuiCase.Contains(host.Screen(), "Who can?", "escalation");
                TuiCase.Contains(host.Screen(), "Last brief", "brief");
            }));

            cases.Add(TuiCase.Sync(Suite, "incoming", "What others sent an employee, with who, how it went and the whole text", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_ada?tab=incoming");
                AssertTrue(host.WaitForText("I may not change the release"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "! Escalation", "urgency");
                host.Press("enter");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top != null), "read\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Who can?", "whole text");
            }));

            cases.Add(TuiCase.Sync(Suite, "notes", "Notes show where they came from; pinning one that came from outside text asks first", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_ada?tab=memory");
                AssertTrue(host.WaitForText("Releases go out on Thursdays."), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Outside text", "where it came from");
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter the note."), "empty: " + form.Error);
                TuiOutsideFixtures.Field<TextAreaField>(form, "Note").Value = "Support works until six.";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", TuiStandingFixtures.Employee + "/memory") == 1, "written");
                AssertEqual("Support works until six.", stub.LastBody<MemoryNoteRequest>("POST", TuiStandingFixtures.Employee + "/memory").Content, "text");
                host.SettleRequests();
                host.Press("down").Press("p");
                AssertTrue(host.WaitForText("Pin this note?"), "asked\n" + host.Screen());
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "anybody could have written it", "why");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", TuiStandingFixtures.Employee + "/memory/mem_2") == 1, "pinned");
                AssertEqual(true, stub.LastBody<MemoryNoteRequest>("PUT", TuiStandingFixtures.Employee + "/memory/mem_2").Pinned, "pinned");
            }));

            cases.Add(TuiCase.Sync(Suite, "how_i_am_reached", "Preferences load, refuse quiet hours that cannot work and save what was chosen", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=notifications");
                AssertTrue(host.WaitForText("Europe/Paris"), "loaded\n" + host.Screen());
                DeliveryPreferencesScreen screen = Find<DeliveryPreferencesScreen>(host);
                screen.End.Value = "22:00";
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("need a start and an end that differ"), "refused\n" + host.Screen());
                AssertEqual(0, stub.CountFor("PUT", Preferences), "not sent");
                screen.End.Value = "06:30";
                screen.Tiers[InboxTierEnum.Problem].Choose(screen.Tiers[InboxTierEnum.Problem].Options.First(o => o.Value == "InAppOnly"));
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", Preferences) == 1, "saved");
                DeliveryPreferences sent = stub.LastBody<DeliveryPreferences>("PUT", Preferences);
                AssertEqual("06:30", sent.QuietHours!.End, "until");
                AssertEqual(DeliveryModeEnum.InAppOnly, sent.Tiers.First(t => t.Tier == InboxTierEnum.Problem).Mode, "problems");
            }));

            cases.Add(TuiCase.Sync(Suite, "webhooks", "A webhook is made, tried and deleted; its secret is shown once and its deliveries say what went wrong", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=notifications&section=endpoints");
                AssertTrue(host.WaitForText("On-call chat"), "listed\n" + host.Screen());
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Pager";
                TuiOutsideFixtures.Field<InputField>(form, "Address").Value = "ftp://pager.example.com";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter an address that starts with https:// or http://."), "address: " + form.Error);
                TuiOutsideFixtures.Field<InputField>(form, "Address").Value = "https://pager.example.com/in";
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("nsec_once_only"), "secret\n" + host.Screen());
                AssertEqual("https://pager.example.com/in", stub.LastBody<NotificationEndpointRequest>("POST", "/api/v1/notification-endpoints").Url, "address");
                host.Press("esc");
                host.SettleRequests();
                host.Press("t");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Endpoint + "/test") == 1, "tried");
                host.SettleRequests();
                host.Press("enter");
                AssertTrue(host.WaitForText("503"), "deliveries\n" + host.Screen());
                host.Tui.Context.Navigate("/server?tab=notifications&section=endpoints");
                AssertTrue(host.WaitForText("On-call chat"), "back");
                host.SettleRequests();
                host.Press("del");
                AssertTrue(host.WaitForText("Delete this webhook?"), "asked\n" + host.Screen());
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("DELETE", Endpoint) == 1, "deleted");
            }));

            cases.Add(TuiCase.Sync(Suite, "regular_user_preferences_only", "Somebody who administers nothing sets only what reaches them", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server(true);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=notifications");
                AssertTrue(host.WaitForText("Europe/Paris"), "theirs\n" + host.Screen());
                TuiCase.NotContains(host.Screen(), "Webhooks", "not the tenant's webhooks");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/notification-endpoints/enumerate"), "not asked for");
            }, TestTags.Negative));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI executive's day", cases: cases);
        }

        // The screen that is shown, through any nested sections.
        private static T Find<T>(TuiTestHost host) where T : class
        {
            AssertTrue(host.PumpUntil(() => Inner(host) is T), typeof(T).Name + "\n" + host.Screen());
            return (T)Inner(host)!;
        }

        private static object? Inner(TuiTestHost host)
        {
            object? screen = host.Tui.Shell.Screen;
            while (screen is HubScreen hub) screen = hub.Content;
            return screen;
        }
    }
}
