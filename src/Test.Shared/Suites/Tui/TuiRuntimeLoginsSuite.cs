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

            cases.Add(TuiCase.Sync(Suite, "list_120x40", "At 120x40 the Logins tab shows the whole account, harness, status words, usage bars with what is left, captain count and host", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("foundation@example.org"), "rows\n" + host.Screen());
                    AssertTrue(host.WaitForText("####-  19%"), "usage bar (81% used, 19% left)\n" + host.Screen());
                    string frame = host.Screen();
                    RuntimeLoginsScreen screen = Screen(host);
                    TuiCase.Contains(frame, "personal@example.com", "account");
                    TuiCase.Contains(frame, "work@example.net", "account on a Harbor");
                    TuiCase.Contains(frame, "codex-a@example.com", "codex account");
                    TuiCase.Contains(frame, "+ Signed in", "status marker and words");
                    TuiCase.Contains(frame, "! Signed out", "signed out marker");
                    TuiCase.Contains(frame, "! Inactive", "inactive (drained) login, the dashboard's word");
                    TuiCase.Contains(frame, "##---  62%", "five-hour bar: 38% used, 62% left");
                    TuiCase.Contains(frame, "###--  36%", "weekly bar: 64% used, 36% left");
                    TuiCase.Contains(frame, "5h left", "five-hour header says the number is what is left");
                    TuiCase.Contains(frame, "Week left", "weekly header says the number is what is left");
                    AssertFalse(screen.Grid.IsCompact, "full bars at 120x40");
                    AssertEqual("studio-mac", screen.Grid.Columns.First(c => c.Key == "host").Value(screen.Grid.Rows.First(r => r.Id == "rlg_work")), "Harbor name in the host column");
                    TuiCase.Contains(frame, "Claude Code", "harness");
                    TuiCase.Contains(frame, "  2", "captain count");
                    AssertEqual(2, screen.CaptainCounts["rlg_foundation"], "captain count from one captain list");
                    AssertEqual(0, stub.CountFor("GET", "/api/v1/runtime-logins/rlg_foundation/usage"), "no per-row usage reads");
                    AssertTrue(stub.Requests.Any(r => r.Contains("/api/v1/runtime-logins?", StringComparison.Ordinal) && r.Contains("includeUsage=true", StringComparison.Ordinal)), "usage on the list: " + String.Join("\n", stub.Requests));
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "list_80x24", "At 80x24 the account stays whole and who, harness, status, both limits left and the captain count all stay on screen (compact percents)", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/captains?tab=logins", RuntimeLoginFixtures.Stub()))
                {
                    AssertTrue(host.WaitForText("foundation@example.org"), "rows\n" + host.Screen());
                    host.PumpUntil(() => host.Screen().Contains("19%", StringComparison.Ordinal), 2000);
                    string frame = host.Screen();
                    RuntimeLoginsScreen screen = Screen(host);
                    AssertTrue(screen.Grid.IsCompact, "compact usage columns at 80 columns\n" + frame);
                    TuiCase.Contains(frame, "5h left", "five-hour column kept");
                    TuiCase.Contains(frame, "Wk left", "weekly column kept");
                    TuiCase.Contains(frame, "Capt", "captain count kept (compact header)");
                    TuiCase.Contains(frame, "Claude Code", "harness kept");
                    TuiCase.Contains(frame, "! Signed out", "status words kept");
                    string foundation = frame.Split('\n').First(l => l.Contains("foundation@example.org", StringComparison.Ordinal));
                    AssertTrue(foundation.Contains("19%", StringComparison.Ordinal) && foundation.Contains("36%", StringComparison.Ordinal), "both limits left on the row: " + foundation);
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
                    RuntimeLoginsScreen screen = Screen(host);
                    AssertTrue(host.PumpUntil(() => screen.Grid.Rows.Any(r => r.Name == "personal-renamed")), "new name\n" + host.Screen());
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
                    AssertTrue(host.WaitForText("##--- 38% used, 62% left"), "usage bar with used and left\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "inactive_keeps_sign_in_status", "UX2-T23: an inactive login reads \"Not verified, inactive\" when the Status column has room and \"Inactive\" when it does not; its page says both", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(200, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("codex-a@example.com"), "rows\n" + host.Screen());
                    AssertTrue(host.WaitForText("! Not verified, inactive"), "both facts when the column has room\n" + host.Screen());
                }

                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("codex-a@example.com"), "rows\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "! Inactive", "the short word when the column has no room");
                    TuiCase.NotContains(host.Screen(), "inactive...", "never cut mid-phrase");
                }

                stub.Json("GET", "/api/v1/runtime-logins/rlg_drained", RuntimeLoginFixtures.Login("rlg_drained", "drained", "ClaudeCode", "drained@example.com", "SignedOut", null, false));
                stub.Json("GET", "/api/v1/runtime-logins/rlg_drained/usage", "{\"LoginId\":\"rlg_drained\",\"CaptainIds\":[],\"Snapshots\":[]}");
                stub.Json("GET", "/api/v1/runtime-logins/rlg_drained/captains", "{\"Success\":true,\"PageNumber\":1,\"PageSize\":100,\"TotalPages\":0,\"TotalRecords\":0,\"Objects\":[]}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_drained", stub))
                {
                    AssertTrue(host.WaitForText("Signed out, inactive"), "login page says both\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "no_usage_words", "UX2-T24: the login page says \"No usage yet\" or \"API key: no plan limits\" where the grid shows -", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_work", stub))
                {
                    AssertTrue(host.WaitForText("work@example.net"), "detail\n" + host.Screen());
                    RuntimeLoginScreen screen = (RuntimeLoginScreen)host.Tui.Shell.Screen!;
                    screen.ShowPanel("usage");
                    AssertTrue(host.WaitForText("No usage yet"), "the dashboard's words\n" + host.Screen());
                    TuiCase.NotContains(host.Screen(), "Unknown", "no Unknown rows when nothing was observed");
                }

                stub.Json("GET", "/api/v1/runtime-logins/rlg_key", RuntimeLoginFixtures.Login("rlg_key", "codex-key", "Codex", null, "SignedIn", mode: "ApiKey"));
                stub.Json("GET", "/api/v1/runtime-logins/rlg_key/usage", "{\"LoginId\":\"rlg_key\",\"CaptainIds\":[],\"Snapshots\":[]}");
                stub.Json("GET", "/api/v1/runtime-logins/rlg_key/captains", "{\"Success\":true,\"PageNumber\":1,\"PageSize\":100,\"TotalPages\":0,\"TotalRecords\":0,\"Objects\":[]}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_key", stub))
                {
                    AssertTrue(host.WaitForText("codex-key"), "detail\n" + host.Screen());
                    RuntimeLoginScreen screen = (RuntimeLoginScreen)host.Tui.Shell.Screen!;
                    screen.ShowPanel("usage");
                    AssertTrue(host.WaitForText("API key: no plan limits"), "API-key words\n" + host.Screen());
                    TuiCase.NotContains(host.Screen(), "No usage observed yet", "no captain-usage hint for an API key");
                }

                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("work@example.net"), "rows\n" + host.Screen());
                    RuntimeLoginsScreen list = Screen(host);
                    AssertEqual("-", list.Grid.Columns.First(c => c.Key == "fiveHour").Value(list.Grid.Rows.First(r => r.Id == "rlg_work")).Trim(), "the grid keeps -");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "signed_out_names_waiting_captains", "UX2: a signed-out login's page names the captains that wait for its sign-in", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                stub.Json("GET", "/api/v1/runtime-logins/rlg_work/captains", "{\"Success\":true,\"PageNumber\":1,\"PageSize\":100,\"TotalPages\":1,\"TotalRecords\":1,\"Objects\":[{\"Id\":\"cpt_w\",\"Name\":\"claude-work\",\"Runtime\":\"ClaudeCode\",\"State\":\"Quarantined\",\"LoginId\":\"rlg_work\"}]}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_work", stub))
                {
                    AssertTrue(host.WaitForText("1 captain(s) wait for this sign-in: claude-work"), "waiting captains\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "expiring_sign_in_next_step", "A signed-in login whose sign-in ends soon says renewal cannot extend it and gives the sign-in next step; one ending later does not", () =>
            {
                DateTime now = DateTime.UtcNow;
                RuntimeLogin soon = new RuntimeLogin { Name = "soon", Status = RuntimeLoginStatusEnum.SignedIn, LoginExpiresUtc = now.AddDays(2) };
                AssertTrue(RuntimeLoginText.ExpiresSoon(soon, now), "two days out is soon");
                AssertFalse(RuntimeLoginText.ExpiresSoon(new RuntimeLogin { Name = "later", Status = RuntimeLoginStatusEnum.SignedIn, LoginExpiresUtc = now.AddDays(25) }, now), "25 days out is not");
                AssertFalse(RuntimeLoginText.ExpiresSoon(new RuntimeLogin { Name = "out", Status = RuntimeLoginStatusEnum.SignedOut, LoginExpiresUtc = now.AddDays(2) }, now), "a signed-out login has its own next step");
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                string json = RuntimeLoginFixtures.Login("rlg_personal", "personal", "ClaudeCode", "personal@example.com", "SignedIn");
                stub.Json("GET", "/api/v1/runtime-logins/rlg_personal", "{\"LoginExpiresUtc\":\"" + now.AddDays(2).ToString("o") + "\"," + json.Substring(1));
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_personal", stub))
                {
                    AssertTrue(host.WaitForText("Renewing the access token does not extend it."), "attention row\n" + host.Screen());
                    AssertTrue(host.Screen().Contains("Run the sign-in command on the login's host", StringComparison.Ordinal), "next step\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "text_helpers", "Usage bars, status words, host labels, and window selection", () =>
            {
                AssertEqual("####-  19%", RuntimeLoginText.LeftBar(81), "left bar fills with what is used, says what is left");
                AssertEqual("-", RuntimeLoginText.LeftBar(null), "unknown left bar");
                AssertEqual("0%", RuntimeLoginText.LeftPercent(140), "left clamps");
                AssertEqual("personal@example.com", RuntimeLoginText.Identity(new RuntimeLogin { Name = "personal", AccountEmail = "personal@example.com" }), "identity is the account");
                AssertEqual("Codex API key", RuntimeLoginText.Identity(new RuntimeLogin { Name = "Codex API key" }), "identity falls back to the name");
                AssertEqual("", RuntimeLoginText.SecondaryName(new RuntimeLogin { Name = "work@example.net", AccountEmail = "work@example.net" }), "no name repeated");
                AssertEqual("personal", RuntimeLoginText.SecondaryName(new RuntimeLogin { Name = "personal", AccountEmail = "personal@example.com" }), "differing name shown");
                AssertEqual("-----   0%", RuntimeLoginText.Bar(0), "empty");
                AssertEqual("##### 100%", RuntimeLoginText.Bar(140), "clamped");
                AssertEqual("-", RuntimeLoginText.Bar(null), "unknown");
                AssertEqual("Admiral", RuntimeLoginText.Host(null, null), "admiral");
                AssertEqual("hbr_x", RuntimeLoginText.Host("hbr_x", new Dictionary<string, string>()), "id fallback");
                RuntimeLogin login = new RuntimeLogin { Name = "x", Status = RuntimeLoginStatusEnum.Expired, Active = false };
                AssertEqual("! Inactive", RuntimeLoginText.Status(login, s => s), "drained login reads Inactive, as on the dashboard");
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
                AssertEqual("Own directory", RuntimeLoginText.ModeWords(RuntimeLoginModeEnum.ConfigDirectory), "mode words");
                AssertEqual("macOS", RuntimeLoginText.PlatformWords(HostPlatformEnum.MacOs), "platform words");
                AssertEqual("", RuntimeLoginText.PlatformWords(HostPlatformEnum.Unknown), "unknown platform hidden");
                AssertEqual("5-hour", RuntimeLoginText.WindowLabel(new UsageWindow { Name = "five_hour", UsedPercent = 1 }), "five-hour window label");
                AssertEqual("Weekly", RuntimeLoginText.WindowLabel(new UsageWindow { Name = "secondary", WindowMinutes = 10080 }), "weekly window label");
                RuntimeLoginCandidate candidate = new RuntimeLoginCandidate { Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.HostDefault, AccountEmail = "codex-b@example.com" };
                AssertEqual("Codex: codex-b@example.com  Host default login", RuntimeLoginForms.CandidateLabel(candidate, s => s), "candidate label");
                Armada.Tui.Services.LocalizationService loc = new Armada.Tui.Services.LocalizationService();
                AssertEqual("2 of 5 matching captains can run it now", Armada.Tui.Screens.Kit.CaptainTargetText.Counts(loc, 5, 2), "preview counts");
                AssertEqual("", Armada.Tui.Screens.Kit.CaptainTargetText.Counts(loc, 0, 0), "no counts before routing");
            }));

            cases.Add(TuiCase.Sync(Suite, "strings_translated", "Every English string of the login screens, forms and the target selector is in the shared catalog for every locale", () =>
            {
                string root = Test.Shared.Infrastructure.ApiSurface.ApiSurfaceFiles.FindRepositoryRoot();
                Armada.Client.Models.I18nCatalog catalog = Armada.Client.ArmadaJson.Deserialize<Armada.Client.Models.I18nCatalog>(System.IO.File.ReadAllText(System.IO.Path.Combine(root, "src", "Armada.Server", "wwwroot", "i18n", "armada.json")))
                    ?? throw new AssertionException("catalog");
                string[] files = new[]
                {
                    "Screens/Build/RuntimeLoginsScreen.cs", "Screens/Build/RuntimeLoginScreen.cs", "Screens/Build/RuntimeLoginForms.cs", "Screens/Build/RuntimeLoginText.cs",
                    "Screens/Kit/CaptainTargetSelector.cs", "Screens/Kit/CaptainTargetText.cs"
                };
                System.Text.RegularExpressions.Regex literal = new System.Text.RegularExpressions.Regex("(?<![A-Za-z0-9_])\"((?:[^\"\\\\]|\\\\.)*)\"");
                HashSet<string> skip = new HashSet<string>(StringComparer.Ordinal) { "fiveHour", "PowerShell", "Enter", "Del", "Stored (...", "); type to replace", "API key ...", "macOS", "Windows", "Linux", "Admiral" };
                List<string> missing = new List<string>();
                foreach (string file in files)
                {
                    foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(root, "src", "Armada.Tui", file)))
                    {
                        string trimmed = line.Trim();
                        if (trimmed.StartsWith("//", StringComparison.Ordinal)) continue;
                        foreach (System.Text.RegularExpressions.Match m in literal.Matches(trimmed))
                        {
                            string text = System.Text.RegularExpressions.Regex.Unescape(m.Groups[1].Value).Trim();
                            if (text.Length < 3 || !text.Any(Char.IsLower) || skip.Contains(text) || text.StartsWith("/", StringComparison.Ordinal)) continue;
                            if (!text.Contains(' ') && text.All(c => Char.IsLower(c) || Char.IsDigit(c) || c == '.' || c == '_' || c == '-' || c == ':' || c == '?' || c == '=' || c == '/')) continue;
                            foreach (KeyValuePair<string, Armada.Client.Models.I18nLocalePack> pack in catalog.Locales)
                            {
                                bool found = (pack.Value.Phrases != null && pack.Value.Phrases.ContainsKey(text)) || (pack.Value.Sections != null && pack.Value.Sections.ContainsKey(text))
                                    || (!text.Contains(' ') && pack.Value.Terms != null && pack.Value.Terms.ContainsKey(text));
                                if (!found) missing.Add(pack.Key + ": " + text);
                            }
                        }
                    }
                }

                AssertEqual(0, missing.Count, "untranslated: " + String.Join("\n", missing.Distinct().Take(40)));
            }));

            cases.Add(TuiCase.Sync(Suite, "detail_open_terminal_when_host_can", "When the sign-in read says the host can, t on the login page posts open-terminal", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                string signIn = "{\"LoginId\":\"rlg_personal\",\"HostPlatform\":\"MacOs\",\"Commands\":[{\"Shell\":\"Posix\",\"Command\":\"claude\"}],\"Notes\":[],\"CanOpenTerminal\":true}";
                stub.Json("GET", "/api/v1/runtime-logins/rlg_personal/sign-in", signIn);
                stub.Json("POST", "/api/v1/runtime-logins/rlg_personal/open-terminal", "{\"LoginId\":\"rlg_personal\",\"Opened\":true}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_personal", stub))
                {
                    AssertTrue(host.WaitForText("Open sign-in terminal"), "action shown\n" + host.Screen());
                    host.Press("t");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/runtime-logins/rlg_personal/open-terminal") == 1), "open-terminal posted");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Text.Contains("A terminal opened"))), "toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "detail_open_terminal_says_why_not", "UT-18: when the host cannot open a terminal, t says so and points at the sign-in command instead of doing nothing", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                string signIn = "{\"LoginId\":\"rlg_personal\",\"HostPlatform\":\"MacOs\",\"Commands\":[{\"Shell\":\"Posix\",\"Command\":\"claude\"}],\"Notes\":[],\"CanOpenTerminal\":false}";
                stub.Json("GET", "/api/v1/runtime-logins/rlg_personal/sign-in", signIn);
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains/logins/rlg_personal", stub))
                {
                    AssertTrue(host.WaitForText("Open sign-in terminal"), "the action is offered\n" + host.Screen());
                    AssertTrue(host.PumpUntil(() => stub.CountFor("GET", "/api/v1/runtime-logins/rlg_personal/sign-in") >= 1), "sign-in read");
                    host.Pump();
                    host.Press("t");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Text.Contains("cannot open a sign-in terminal"))), "the reason is shown\n" + host.Screen());
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/runtime-logins/rlg_personal/open-terminal"), "nothing posted");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "add_form_directory_hint_follows_data_dir", "UT-18: the add form does not claim the managed directory is under ~/.armada/logins (it follows ARMADA_DATA_DIR)", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", RuntimeLoginFixtures.Stub()))
                {
                    AssertTrue(host.WaitForText("personal@example.com"), "rows");
                    host.Press("n");
                    AssertTrue(host.WaitForText("Config Directory"), "form\n" + host.Screen());
                    string frame = host.Screen();
                    AssertFalse(frame.Contains("~/.armada/logins", StringComparison.Ordinal), "no fixed home path in the hint\n" + frame);
                    TuiCase.Contains(frame, "data directory", "the hint names the data directory");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "discover_and_adopt", "d discovers untracked logins on the chosen host and adopts the picked one under a name", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                stub.Json("GET", "/api/v1/runtime-logins/discover", "{\"HarborId\":\"hbr_mac\",\"Candidates\":[{\"Runtime\":\"Codex\",\"HarborId\":\"hbr_mac\",\"Mode\":\"HostDefault\",\"Status\":\"SignedIn\",\"AccountEmail\":\"codex-b@example.com\"}]}");
                stub.Json("POST", "/api/v1/runtime-logins/adopt", RuntimeLoginFixtures.Login("rlg_b", "codex-b", "Codex", "codex-b@example.com", "SignedIn", "hbr_mac"));
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/captains?tab=logins", stub))
                {
                    AssertTrue(host.WaitForText("personal@example.com"), "rows");
                    host.Press("d");
                    AssertTrue(host.WaitForText("Discover logins on"), "host picker\n" + host.Screen());
                    host.Type("studio").Press("enter");
                    AssertTrue(host.WaitForText("Adopt a login"), "candidate picker\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "codex-b@example.com", "candidate account");
                    host.Press("enter");
                    AssertTrue(host.WaitForText("Adopt Login"), "name form\n" + host.Screen());
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/runtime-logins/adopt") == 1), "adopt posted: " + String.Join("\n", stub.Requests));
                    RuntimeLoginAdoptRequest adopt = stub.LastBody<RuntimeLoginAdoptRequest>("POST", "/api/v1/runtime-logins/adopt");
                    AssertEqual("codex-b", adopt.Name, "suggested name from the account");
                    AssertEqual("hbr_mac", adopt.HarborId, "candidate host");
                    AssertEqual(RuntimeLoginModeEnum.HostDefault, adopt.Mode, "candidate mode");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "usage_limits_by_login", "Activity > Account Limits groups snapshots by the login they were captured under, host default last", () =>
            {
                StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                stub.Json("GET", "/api/v1/captains", "{\"Success\":true,\"Objects\":[" +
                    "{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\",\"LoginId\":\"rlg_personal\",\"Login\":{\"Id\":\"rlg_personal\",\"Name\":\"personal\",\"HostName\":\"Admiral\",\"AccountEmail\":\"personal@example.com\",\"Status\":\"SignedIn\"}}," +
                    "{\"Id\":\"cpt_9\",\"Name\":\"claude-9\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\"}],\"TotalRecords\":2}");
                stub.Json("GET", "/api/v1/usage/latest", "{\"Objects\":[" +
                    "{\"HostId\":\"host-unbound\",\"Provider\":\"anthropic\",\"Status\":\"Ok\",\"CapturedUtc\":\"2026-11-01T00:00:00Z\",\"CaptainIds\":[\"cpt_9\"],\"Windows\":[{\"name\":\"five_hour\",\"usedPercent\":10}]}," +
                    "{\"HostId\":\"host-bound\",\"Provider\":\"anthropic\",\"Status\":\"Ok\",\"CapturedUtc\":\"2026-11-01T00:00:00Z\",\"LoginId\":\"rlg_personal\",\"CaptainIds\":[\"cpt_1\"],\"Windows\":[{\"name\":\"five_hour\",\"usedPercent\":40}]}],\"TotalPages\":1}");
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
                    new UsageSnapshotView { Id = "2", LoginId = "rlg_b", CaptainIds = new List<string> { "cpt_b" } },
                    new UsageSnapshotView { Id = "3", LoginId = "rlg_a", CaptainIds = new List<string> { "cpt_x", "cpt_a" } },
                    new UsageSnapshotView { Id = "4", CaptainIds = new List<string> { "cpt_a" } },
                    new UsageSnapshotView { Id = "5", LoginId = "rlg_gone", CaptainIds = new List<string> { "cpt_b" } }
                };
                List<Armada.Tui.Screens.Activity.UsageLoginGroup> groups = Armada.Tui.Screens.Activity.UsageLoginGrouping.Group(views, map);
                AssertEqual("rlg_a,rlg_b,rlg_gone,", String.Join(",", groups.Select(g => g.LoginId ?? "")), "by name, unbound last");
                AssertEqual("1,4", String.Join(",", groups[3].Views.Select(v => v.Id)), "host default snapshots stay host default even when a member captain is bound now (UX2-T19)");
                AssertEqual("5", groups[2].Views[0].Id, "a snapshot keeps its login after the captain is rebound");
                AssertEqual("rlg_gone", groups[2].Login!.Name, "a login no captain is bound to any more is named by its id");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI runtime logins", cases: cases);
        }

        private static RuntimeLoginsScreen Screen(TuiTestHost host)
        {
            return (RuntimeLoginsScreen)((HubScreen)host.Tui.Shell.Screen!).Content;
        }
    }
}
