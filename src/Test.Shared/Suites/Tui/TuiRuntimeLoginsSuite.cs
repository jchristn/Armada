namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The runtime login screens (ML-8.4, ML-8.6) against a stubbed client: the Logins tab at 80x24 and 120x40 with the
    /// account column whole, usage bars as text, verify, sign-in commands, live refresh on <c>login.changed</c>, the
    /// create form (masked API key), delete with unbind, and the detail page.
    /// </summary>
    public sealed class TuiRuntimeLoginsSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.RuntimeLogins";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "list_120x40", "At 120x40 the Logins tab shows harness, name, whole account, status words, usage bars, host, and captain count", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", RuntimeLoginFixtures.Stub()))
                {
                    AssertTrue(host.WaitForText("foundation@example.org"), "rows\n" + host.Screen());
                    AssertTrue(host.WaitForText("####-  81%"), "usage bar\n" + host.Screen());
                    string frame = host.Screen();
                    RuntimeLoginsScreen screen = Screen(host);
                    TuiCase.Contains(frame, "personal@example.com", "account");
                    TuiCase.Contains(frame, "work@example.net", "account on a Harbor");
                    TuiCase.Contains(frame, "codex-a@example.com", "codex account");
                    TuiCase.Contains(frame, "+ Signed in", "status marker and words");
                    TuiCase.Contains(frame, "! Signed out", "signed out marker");
                    TuiCase.Contains(frame, "! Drained", "inactive login");
                    TuiCase.Contains(frame, "##---  38%", "five-hour bar");
                    TuiCase.Contains(frame, "###--  64%", "weekly bar");
                    AssertEqual("studio-mac", screen.Grid.Columns.First(c => c.Key == "host").Value(screen.Grid.Rows.First(r => r.Id == "rlg_work")), "Harbor name in the host column");
                    TuiCase.Contains(frame, "Claude Code", "harness");
                    TuiCase.Contains(frame, "  2", "captain count");
                    AssertEqual(2, screen.Usage["rlg_foundation"].CaptainIds.Count, "captain count source");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "list_80x24", "At 80x24 the account column stays whole and the bars stay readable", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/captains?tab=logins", RuntimeLoginFixtures.Stub()))
                {
                    AssertTrue(host.WaitForText("foundation@example.org"), "rows\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "personal@example.com", "account not truncated");
                    TuiCase.Contains(frame, "work@example.net", "account not truncated");
                    foreach (string line in frame.Split('\n'))
                        AssertFalse(line.Contains("@example.") && !line.Contains("example.com") && !line.Contains("example.org") && !line.Contains("example.net"), "no wrapped account: " + line);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "verify_and_sign_in", "v verifies the login under the cursor; s shows the sign-in commands and y copies one", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("work@example.net"), "rows\n" + host.Screen());
                    RuntimeLoginsScreen screen = Screen(host);
                    host.Press("home");
                    while (screen.Grid.Current != null && screen.Grid.Current.Id != "rlg_work") host.Press("down");
                    AssertEqual("rlg_work", screen.Grid.Current!.Id, "cursor on work");
                    host.Press("v");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/runtime-logins/rlg_work/verify") == 1), "verify posted");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Text.Contains("Signed in") && t.Text.Contains("work@example.net"))), "verify toast");
                    host.Press("i");
                    AssertTrue(host.WaitForText("CLAUDE_CONFIG_DIR=~/.armada/logins/work claude"), "sign-in command\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Sign in as work@example.net", "host note");
                    host.Press("y");
                    host.Press("esc");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "live_refresh", "login.changed reloads the list", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("personal@example.com"), "rows");
                    int before = stub.CountFor("GET", "/api/v1/runtime-logins");
                    stub.Json("GET", "/api/v1/runtime-logins", RuntimeLoginFixtures.List().Replace("\"Name\":\"personal\"", "\"Name\":\"personal-renamed\""));
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("login.changed", "{\"id\":\"rlg_personal\"}"));
                    AssertTrue(host.PumpUntil(() => stub.CountFor("GET", "/api/v1/runtime-logins") > before), "reloaded");
                    AssertTrue(host.WaitForText("personal-renamed"), "new name\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "create_form", "n opens Add Login; the API key field is masked and only shown for API-key mode; submit posts the request and opens the sign-in commands", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("personal@example.com"), "rows");
                    host.Press("n");
                    AssertTrue(host.WaitForText("Add Login"), "form\n" + host.Screen());
                    FormDialog dialog = (FormDialog)host.App.Modals.Top!;
                    FormView view = dialog.Form;
                    InputField name = (InputField)view.Rows.First(r => r.Label == "Name").Field!;
                    InputField key = (InputField)view.Rows.First(r => r.Label == "API Key").Field!;
                    SelectField<string> mode = (SelectField<string>)view.Rows.First(r => r.Label == "Mode").Field!;
                    SelectField<string> hostField = (SelectField<string>)view.Rows.First(r => r.Label == "Host").Field!;
                    AssertTrue(key.Masked, "key masked");
                    AssertFalse(key.Visible, "key hidden outside API-key mode");
                    AssertTrue(hostField.Options.Any(o => o.Value == "hbr_mac"), "Harbor offered as a host");
                    mode.Choose(mode.Options.First(o => o.Value == "ApiKey"));
                    AssertTrue(key.Visible, "key shown for API-key mode");
                    mode.Choose(mode.Options.First(o => o.Value == "ConfigDirectory"));
                    name.Value = "spare";
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/runtime-logins") == 1), "create posted");
                    RuntimeLoginRequest body = stub.LastBody<RuntimeLoginRequest>("POST", "/api/v1/runtime-logins");
                    AssertEqual("spare", body.Name, "name");
                    AssertEqual<AgentRuntimeEnum?>(AgentRuntimeEnum.ClaudeCode, body.Runtime, "runtime");
                    AssertEqual<RuntimeLoginModeEnum?>(RuntimeLoginModeEnum.ConfigDirectory, body.Mode, "mode");
                    AssertNull(body.ApiKey, "no key sent");
                    AssertNull(body.HarborId, "Admiral host");
                    AssertTrue(host.WaitForText("CLAUDE_CONFIG_DIR=~/.armada/logins/spare claude"), "sign-in shown after create\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "delete_unbinds", "Delete confirms and unbinds bound captains", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("codex-a@example.com"), "rows");
                    RuntimeLoginsScreen screen = Screen(host);
                    host.Press("home");
                    while (screen.Grid.Current != null && screen.Grid.Current.Id != "rlg_codexa") host.Press("down");
                    host.Press("del");
                    AssertTrue(host.WaitForText("The account itself is not signed out."), "confirm text\n" + host.Screen());
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.Saw("DELETE", "/api/v1/runtime-logins/rlg_codexa", r => r.QueryValue("unbind") == "true")), "delete with unbind: " + String.Join("\n", stub.Requests));
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "detail", "The login page shows the account, next step for a signed-out login, bound captains, and the sign-in commands; v verifies", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_work", stub))
                {
                    AssertTrue(host.WaitForText("work@example.net"), "detail\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Run the sign-in command", "next step");
                    TuiCase.Contains(host.Screen(), "studio-mac", "host");
                    RuntimeLoginScreen screen = (RuntimeLoginScreen)host.Tui.Shell.Screen!;
                    screen.ShowPanel("sign-in");
                    AssertTrue(host.WaitForText("CLAUDE_CONFIG_DIR=~/.armada/logins/work claude"), "sign-in panel\n" + host.Screen());
                    host.Press("v");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/runtime-logins/rlg_work/verify") == 1), "verify");
                }

                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_personal", stub))
                {
                    AssertTrue(host.WaitForText("personal@example.com"), "detail\n" + host.Screen());
                    RuntimeLoginScreen screen = (RuntimeLoginScreen)host.Tui.Shell.Screen!;
                    screen.ShowPanel("captains");
                    AssertTrue(host.WaitForText("claude-1"), "bound captain\n" + host.Screen());
                    screen.ShowPanel("usage");
                    AssertTrue(host.WaitForText("##---  38%"), "usage bar\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "text_helpers", "Usage bars, status words, host labels, and window selection", () =>
            {
                AssertEqual("-----   0%", RuntimeLoginText.Bar(0), "empty");
                AssertEqual("##### 100%", RuntimeLoginText.Bar(140), "clamped");
                AssertEqual("-", RuntimeLoginText.Bar(null), "unknown");
                AssertEqual("Admiral", RuntimeLoginText.Host(null, null), "admiral");
                AssertEqual("hbr_x", RuntimeLoginText.Host("hbr_x", new Dictionary<string, string>()), "id fallback");
                RuntimeLogin login = new RuntimeLogin { Name = "x", Status = RuntimeLoginStatusEnum.Expired, Active = false };
                AssertEqual("! Drained", RuntimeLoginText.Status(login, s => s), "drained status");
                login.Active = true;
                AssertEqual("! Expired", RuntimeLoginText.Status(login, s => s), "status");
                RuntimeLoginUsage usage = new RuntimeLoginUsage { LoginId = "rlg_1" };
                usage.Snapshots.Add(new UsageSnapshotView { CapturedUtc = DateTime.UtcNow, Windows = new List<UsageWindow>
                {
                    new UsageWindow { Name = "primary", UsedPercent = 20, WindowMinutes = 300 },
                    new UsageWindow { Name = "secondary", UsedPercent = 70, WindowMinutes = 10080 },
                    new UsageWindow { Name = "opus weekly", UsedPercent = 99, WindowMinutes = 10080, Model = "opus" }
                } });
                AssertEqual<double?>(20, RuntimeLoginText.FiveHour(usage), "five hour");
                AssertEqual<double?>(70, RuntimeLoginText.Weekly(usage), "weekly ignores model windows");
                login.Mode = RuntimeLoginModeEnum.ApiKey;
                login.HasApiKey = true;
                login.ApiKeyPreview = "ab12";
                AssertEqual("API key ...ab12", RuntimeLoginText.Account(login), "API key account");
            }));

            cases.Add(TuiCase.Sync(Suite, "usage_limits_by_login", "Activity > Account Limits groups snapshots by the reporting captains' login, host default last", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                stub.Json("GET", "/api/v1/captains", "{\"Success\":true,\"Objects\":[" +
                    "{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\",\"LoginId\":\"rlg_personal\",\"Login\":{\"Id\":\"rlg_personal\",\"Name\":\"personal\",\"HostName\":\"Admiral\",\"AccountEmail\":\"personal@example.com\",\"Status\":\"SignedIn\"}}," +
                    "{\"Id\":\"cpt_9\",\"Name\":\"claude-9\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\"}],\"TotalRecords\":2}");
                stub.Json("GET", "/api/v1/usage/latest", "{\"Objects\":[" +
                    "{\"HostId\":\"host-unbound\",\"Provider\":\"anthropic\",\"Status\":\"Ok\",\"CapturedUtc\":\"2026-11-01T00:00:00Z\",\"CaptainIds\":[\"cpt_9\"],\"Windows\":[{\"name\":\"five_hour\",\"usedPercent\":10}]}," +
                    "{\"HostId\":\"host-bound\",\"Provider\":\"anthropic\",\"Status\":\"Ok\",\"CapturedUtc\":\"2026-11-01T00:00:00Z\",\"CaptainIds\":[\"cpt_1\"],\"Windows\":[{\"name\":\"five_hour\",\"usedPercent\":40}]}],\"TotalPages\":1}");
                using (TuiTestHost host = TuiCase.SignedIn(140, 60, "/activity?source=usage-limits", stub))
                {
                    AssertTrue(host.WaitForText("Login: personal (personal@example.com), Admiral"), "login group\n" + host.Screen());
                    string frame = host.Screen();
                    int bound = frame.IndexOf("Login: personal", StringComparison.Ordinal);
                    int unbound = frame.IndexOf("Host default login", StringComparison.Ordinal);
                    AssertTrue(unbound > bound, "host default group last\n" + frame);
                    AssertTrue(frame.IndexOf("host-bound", StringComparison.Ordinal) < unbound && frame.IndexOf("host-unbound", StringComparison.Ordinal) > unbound, "snapshots under their groups\n" + frame);
                }

                Dictionary<string, RuntimeLoginSummary> map = new Dictionary<string, RuntimeLoginSummary> { { "cpt_b", new RuntimeLoginSummary { Id = "rlg_b", Name = "beta" } }, { "cpt_a", new RuntimeLoginSummary { Id = "rlg_a", Name = "alpha" } } };
                List<UsageSnapshotView> views = new List<UsageSnapshotView>
                {
                    new UsageSnapshotView { Id = "1", CaptainIds = new List<string> { "cpt_x" } },
                    new UsageSnapshotView { Id = "2", CaptainIds = new List<string> { "cpt_b" } },
                    new UsageSnapshotView { Id = "3", CaptainIds = new List<string> { "cpt_x", "cpt_a" } }
                };
                List<Armada.Tui.Screens.Activity.UsageLoginGroup> groups = Armada.Tui.Screens.Activity.UsageLoginGrouping.Group(views, map);
                AssertEqual("rlg_a,rlg_b,", String.Join(",", groups.Select(g => g.LoginId ?? "")), "by name, unbound last");
                AssertEqual("1", groups[2].Views[0].Id, "unbound snapshot");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI runtime logins", cases: cases);
        }

        private static RuntimeLoginsScreen Screen(TuiTestHost host)
        {
            return (RuntimeLoginsScreen)((HubScreen)host.Tui.Shell.Screen!).Content;
        }
    }
}
