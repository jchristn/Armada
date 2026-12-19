namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// UX pass of the screens for callers outside, tasks and the Vault (AG-4.27) at 80x24 and 120x40: every confirmation can be
    /// read to its end, and every phrase is in every catalog locale. Frames are written to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class TuiOutsideUxSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.OutsideUx";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                string suffix = width + "x" + height;

                cases.Add(TuiCase.Sync(Suite, "directory_" + suffix, "The Directory, who can reach an employee, and adding a remote one at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiOutsideFixtures.Server(), "/organization?tab=directory", width, height);
                    AssertTrue(host.WaitForText("Researcher"), "rows\n" + host.Screen());
                    string list = TuiUxCaptureSuite.Save(host, "outside-directory-" + suffix);
                    TuiCase.Contains(list, "Open to", "the column stays at this width");
                    TuiCase.Contains(list, "(remote)", "the marker stays at this width");
                    host.Press("o");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "outside-exposure-form-" + suffix);
                    SelectField<EmployeeExposureEnum> who = TuiOutsideFixtures.Field<SelectField<EmployeeExposureEnum>>(form, "Open to");
                    host.Press("enter");
                    host.Pump();
                    TuiUxCaptureSuite.Save(host, "outside-exposure-picker-" + suffix);
                    host.Press("esc");
                    who.Choose(who.Options.First(o => o.Value == EmployeeExposureEnum.Public));
                    host.Press("ctrl+s");
                    Whole(host, "outside-exposure-confirm-" + suffix);
                    host.Press("esc").Press("n");
                    form = TuiOutsideFixtures.Form(host);
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "outside-remote-form-" + suffix);
                    TuiOutsideFixtures.Field<InputField>(form, "Address").Value = "http://agents.example.com/a2a/reviewer";
                    SelectField<string> secret = TuiOutsideFixtures.Field<SelectField<string>>(form, "Credential");
                    AssertTrue(host.PumpUntil(() => secret.Options.Count == 2), "secrets");
                    secret.Choose(secret.Options.Last());
                    host.Press("ctrl+s");
                    Whole(host, "outside-remote-confirm-" + suffix);
                }));

                cases.Add(TuiCase.Sync(Suite, "remote_page_" + suffix, "A remote employee whose card changed at " + suffix, () =>
                {
                    RemoteEmployee record = TuiOutsideFixtures.RemoteRecord();
                    record.Agent.State = RemoteAgentStateEnum.CardChanged;
                    record.Agent.PendingCardJson = "{}";
                    record.CardChanges = Enumerable.Range(1, 12).Select(i => "Skill " + i + " was added: reads release notes and answers questions about what changed for customers").ToList();
                    StubHttpHandler stub = TuiOutsideFixtures.Server();
                    stub.Json("GET", "/api/v1/remote-employees/emp_remote", ArmadaJson.Serialize(record));
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_remote", width, height);
                    AssertTrue(host.WaitForText("Partner Reviewer"), "page\n" + host.Screen());
                    host.SettleRequests();
                    string page = TuiUxCaptureSuite.Save(host, "outside-remote-page-" + suffix);
                    TuiCase.Contains(page, "Waits: its Agent Card changed", "what needs the person is on the first page");
                    host.Press("a");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "confirmation");
                    Whole(host, "outside-remote-accept-" + suffix);
                }));

                cases.Add(TuiCase.Sync(Suite, "peers_" + suffix, "Peers at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiOutsideFixtures.Server(), "/organization?tab=peers", width, height);
                    AssertTrue(host.WaitForText("Northwind"), "rows\n" + host.Screen());
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "outside-peers-" + suffix);
                    host.Press("n");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "outside-peer-form-" + suffix);
                    TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Northwind agents";
                    TuiOutsideFixtures.Field<MultiSelectField<DutyEnum>>(form, "Or anyone by duty").SetValues(new[] { DutyEnum.Judge, DutyEnum.Record });
                    host.Press("ctrl+s");
                    Whole(host, "outside-peer-confirm-" + suffix);
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "asked");
                    host.Press("y");
                    AssertTrue(host.WaitForText("peer_once_only"), "credential\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "outside-peer-credential-" + suffix);
                    host.Press("esc");
                    host.Tui.Context.Navigate("/peers/per_1");
                    AssertTrue(host.WaitForText("Employees it can send tasks to"), "page\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "outside-peer-page-" + suffix);
                }));

                cases.Add(TuiCase.Sync(Suite, "tasks_" + suffix, "Agent tasks at " + suffix, () =>
                {
                    StubHttpHandler stub = TuiOutsideFixtures.Server();
                    stub.Json("GET", "/api/v1/agent-tasks/tsk_1", ArmadaJson.Serialize(TuiOutsideFixtures.Detail(AgentTaskStateEnum.AuthRequired)));
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/activity?source=tasks", width, height);
                    AssertTrue(host.WaitForText("Compare the two"), "rows\n" + host.Screen());
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "outside-tasks-" + suffix);
                    host.Press("enter");
                    AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is AgentTaskScreen s && s.Entity != null), "page");
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "outside-task-" + suffix);
                    AgentTaskScreen screen = TuiEntityFixtures.Screen<AgentTaskScreen>(host);
                    screen.ShowPanel("history");
                    host.Pump();
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "outside-task-history-" + suffix), "Cost table", "every step fits");
                }));

                cases.Add(TuiCase.Sync(Suite, "vault_" + suffix, "The Vault and the signing keys at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiOutsideFixtures.Server(), "/server?tab=vault", width, height);
                    AssertTrue(host.WaitForText("partner-token"), "rows\n" + host.Screen());
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "outside-vault-" + suffix);
                    host.Press("enter");
                    AssertTrue(host.WaitForText("Value written by"), "details");
                    TuiUxCaptureSuite.Save(host, "outside-secret-" + suffix);
                    host.Press("esc").Press("v");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    TuiOutsideFixtures.Field<InputField>(form, "Reason").Value = "Setting up the new host";
                    host.Pump();
                    TuiUxCaptureSuite.Save(host, "outside-reveal-form-" + suffix);
                    host.Press("enter");
                    AssertTrue(host.WaitForText("value-of-the-secret"), "value");
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "outside-reveal-" + suffix), "Moving the partner", "who saw it before fits");
                    host.Press("esc").Press("n");
                    TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "outside-store-" + suffix);
                    host.Press("esc");
                    host.Tui.Context.Navigate("/server?tab=a2a");
                    AssertTrue(host.WaitForText("Signs new cards"), "keys\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "outside-keys-" + suffix);
                }));
            }

            cases.Add(TuiCase.Sync(Suite, "long_confirmation_scrolls", "A confirmation longer than the screen says there is more, scrolls to its end and keeps its buttons", () =>
            {
                using TuiTestHost host = TuiCase.SignedIn(80, 24, "/organization?tab=peers", TuiOutsideFixtures.Server());
                host.Tui.Context.Confirm("Register this peer?", String.Join("\n", Enumerable.Range(1, 40).Select(i => "Line " + i + ".")), () => { }, "Register");
                host.Pump();
                string first = host.Screen();
                TuiCase.Contains(first, "More below: press Down", "said");
                TuiCase.Contains(first, "[ Register ]", "buttons");
                TuiCase.NotContains(first, "Line 40.", "the end is not on the first page");
                for (int i = 0; i < 40; i++) host.Press("down");
                TuiCase.Contains(host.Screen(), "Line 40.", "the end");
                TuiCase.Contains(host.Screen(), "End of the text", "said");
                for (int i = 0; i < 40; i++) host.Press("up");
                TuiCase.Contains(host.Screen(), "Line 1.", "and back");
            }));

            cases.Add(TuiCase.Sync(Suite, "words_translated", "Every phrase of these screens is in every catalog locale with its placeholders", () =>
            {
                string path = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json");
                I18nCatalog catalog = ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(path)) ?? throw new AssertionException("catalog");
                AssertTrue(catalog.Locales.Count >= 8, "locales: " + catalog.Locales.Count);
                List<string> missing = new List<string>();
                foreach (KeyValuePair<string, I18nLocalePack> locale in catalog.Locales)
                {
                    foreach (string phrase in Spoken())
                    {
                        string? text = locale.Value.Phrases.TryGetValue(phrase, out string? own) ? own : locale.Value.Terms.TryGetValue(phrase, out string? term) ? term : null;
                        if (text == null) missing.Add(locale.Key + ": " + phrase);
                        else if (String.IsNullOrWhiteSpace(text)) missing.Add(locale.Key + " (empty): " + phrase);
                        else if (Placeholders(phrase) != Placeholders(text)) missing.Add(locale.Key + " (placeholders): " + phrase);
                    }
                }

                if (missing.Count > 0) throw new AssertionException("untranslated: " + String.Join("; ", missing));
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI callers outside, tasks and Vault UX", cases: cases);
        }

        // The confirmation on top is read to its last line, scrolling when the screen is too small for all of it.
        private static void Whole(TuiTestHost host, string name)
        {
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "confirmation\n" + host.Screen());
            ConfirmDialog confirm = (ConfirmDialog)host.App.Modals.Top!;
            TuiUxCaptureSuite.Save(host, name);
            string last = confirm.Message.TrimEnd().Split('\n').Last();
            string end = String.Join(" ", last.Split(' ').TakeLast(2));
            for (int i = 0; i < 30 && !host.Screen().Contains(end, StringComparison.Ordinal); i++) host.Press("down");
            TuiCase.Contains(host.Screen(), end, "the end of the confirmation can be read");
        }

        // What the screens can say by value: each answer of the text classes, read from the enums so that a new value is caught.
        private static IEnumerable<string> Spoken()
        {
            List<string> words = new List<string>(TuiOutsidePhrases.All);
            foreach (EmployeeExposureEnum exposure in Enum.GetValues<EmployeeExposureEnum>()) words.AddRange(new[] { ExposureText.Name(exposure), ExposureText.Short(exposure), ExposureText.Meaning(exposure) });
            foreach (AgentTaskStateEnum state in Enum.GetValues<AgentTaskStateEnum>()) words.Add(AgentTaskText.State(state));
            foreach (A2APeerStateEnum state in Enum.GetValues<A2APeerStateEnum>()) words.Add(PeersScreen.StateText(state));
            foreach (RemoteAgentStateEnum state in Enum.GetValues<RemoteAgentStateEnum>()) words.Add(RemoteText.State(state));
            foreach (SecretKindEnum kind in Enum.GetValues<SecretKindEnum>()) words.Add(SecretDialogs.KindText(kind));
            foreach (A2ASigningKeyStateEnum state in Enum.GetValues<A2ASigningKeyStateEnum>()) words.Add(A2AScreen.StateText(state));
            foreach (string kind in Enum.GetNames<AgentTaskKindEnum>().Concat(Enum.GetNames<AgentTaskEventKindEnum>())) words.Add(kind);
            words.AddRange(new[] { RemoteText.Signature(true, true), RemoteText.Signature(true, false), RemoteText.Signature(false, false) });
            return words.Distinct(StringComparer.Ordinal);
        }

        private static string Placeholders(string text)
        {
            return String.Join(",", System.Text.RegularExpressions.Regex.Matches(text, "{{[a-z]+}}").Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal));
        }
    }
}
