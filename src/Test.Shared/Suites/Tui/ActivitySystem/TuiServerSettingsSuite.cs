namespace Test.Shared.Suites.Tui.ActivitySystem
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui.Bodies;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Headless flows for the Settings, Server tab against a stubbed server: sections and values, per-group save
    /// with Ctrl+S, validation, retention, backup to a file, restore from a file, rebuild log polling, confirmed
    /// server actions, proxy-mode blocking, and tenant-admin gating.
    /// </summary>
    public sealed class TuiServerSettingsSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.System.Server";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "renders_sections", "Every section renders with values from the settings stub", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    string frame = host.Screen();
                    TuiScreenDump.Write("server-settings", frame);
                    TuiCase.Contains(frame, "Server Settings", "title");
                    TuiCase.Contains(frame, "Healthy", "health card");
                    TuiCase.Contains(frame, "Online (HTTP)", "connection card");
                    TuiCase.Contains(frame, "0.9.0", "version");
                    List<string> sections = screen.Form.Rows.Where(r => r.IsSection).Select(r => r.Label).ToList();
                    foreach (string s in new[] { "Server Configuration", "Rebuild Armada", "Agent Settings", "Repository Health", "Scored criteria", "Thresholds", "Vessel Import", "Fleet Actions", "Data Retention", "Remote Control", "MCP Configuration", "System Paths", "Database Backup", "Server Actions" })
                    {
                        AssertTrue(sections.Contains(s), "section " + s);
                    }

                    AssertEqual("7890", screen.AdmiralPort.Value, "admiral port");
                    AssertEqual("12", screen.MaxCaptains.Value, "max captains");
                    AssertEqual("vsl_self", screen.SelfVessel.Value, "self vessel");
                    AssertEqual("PullRequest", screen.DefaultLandingMode.Value, "default landing mode");
                    AssertEqual("360", screen.HealthFields["intervalMinutes"].Value, "rh interval");
                    AssertTrue(screen.Criteria[Armada.Core.Enums.VesselHealthCriterionEnum.Branches].Value, "criterion on");
                    AssertFalse(screen.Criteria[Armada.Core.Enums.VesselHealthCriterionEnum.CommitRecency].Value, "criterion off");
                    AssertEqual("/src\n/work", screen.AllowedRoots.Value, "roots");
                    AssertEqual("8", screen.FleetMaxConcurrency.Value, "fleet");
                    AssertEqual("45", screen.RetentionJobs.Value, "retention jobs");
                    AssertEqual("https://proxy.example/tunnel", screen.TunnelUrl.Value, "tunnel url");
                    AssertTrue(screen.ProxyPassword.Masked, "password masked");
                    AssertEqual("/data/armada", screen.Values["Data Directory"].Text, "data dir");
                    TuiCase.Contains(screen.Values["mcp.claude.http"].Text, "http://localhost:7891/mcp", "mcp http");
                    AssertEqual("claude mcp add --scope user armada -- armada mcp stdio", screen.Values["mcp.claude.stdio"].Text, "mcp stdio");
                    TuiCase.Contains(screen.Values["mcp.codex.http"].Text, "[mcp_servers.armada]", "codex http table");
                    TuiCase.Contains(screen.Values["mcp.codex.http"].Text, "http://localhost:7891/mcp", "codex http url");
                    TuiCase.Contains(screen.Values["mcp.codex.stdio"].Text, "command = \"armada\"", "codex stdio command");
                    TextBlock? codexLocation = null;
                    foreach (FormRow row in screen.Form.Rows)
                    {
                        TextBlock? block = row.Field as TextBlock;
                        if (block != null && block.Text.Contains(".codex/", StringComparison.Ordinal)) codexLocation = block;
                    }

                    AssertTrue(codexLocation != null, "codex location field");
                    TuiCase.Contains(codexLocation!.Text, "config.toml", "codex location");
                    foreach (ServerSettingsGroup g in screen.Groups.Values) AssertFalse(g.IsDirty, "clean after load: " + g.Key);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "save_with_ctrl_s", "Editing a number and Ctrl+S saves only that group", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    screen.Form.Scope.Focus(screen.MaxCaptains);
                    host.Press("ctrl+u").Type("20").Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    StubRequest put = stub.Last("PUT", "/api/v1/settings");
                    AssertEqual(20, put.BodyAs<ServerSettingsUpdateBody>().MaxCaptains, "new value: " + put.Body);
                    AssertFalse(JsonShape.HasPropertyAnywhere(put.Body, "Retention"), "only the group: " + put.Body);
                    AssertTrue(host.WaitForText("Server configuration saved"), "toast");
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Server configuration saved"), "success toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "default_landing_mode_save", "Agent Settings offers every landing mode and saves the chosen default landing mode", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    List<string> values = screen.DefaultLandingMode.Options.Select(o => o.Value).ToList();
                    AssertEqual("LocalMerge,MergeAndPush,PullRequest,MergeQueue,None", String.Join(",", values), "every mode, no inherit entry");
                    AssertFalse(screen.Groups["agent"].IsDirty, "clean before the change");
                    screen.DefaultLandingMode.SetValue("MergeAndPush");
                    AssertTrue(screen.Groups["agent"].IsDirty, "dirty after the change");
                    screen.Form.Scope.Focus(screen.HeartbeatInterval);
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    StubRequest put = stub.Last("PUT", "/api/v1/settings");
                    AssertEqual("MergeAndPush", put.BodyAs<ServerSettingsUpdateBody>().LandingMode, "landing mode sent: " + put.Body);
                    AssertFalse(JsonShape.HasPropertyAnywhere(put.Body, "AutoCreatePr"), "the removed pull request toggle is not sent: " + put.Body);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "require_harbor_for_launch_save", "Agent Settings loads Require Harbor for Launch and saves the toggled value", () =>
            {
                StubHttpHandler stub = Stub(false);
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertTrue(screen.RequireHarborForLaunch.Visible, "shown when the server reports it");
                    AssertFalse(screen.RequireHarborForLaunch.Value, "loaded value");
                    AssertFalse(screen.Groups["agent"].IsDirty, "clean before the change");
                    screen.Form.Scope.Focus(screen.RequireHarborForLaunch);
                    AssertTrue(ReferenceEquals(screen.RequireHarborForLaunch, screen.Form.Scope.Focused), "focusable");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Require Harbor for Launch", "caption");
                    TuiCase.Contains(frame, "waits for a Harbor", "help text");
                    host.Press("space");
                    AssertTrue(screen.RequireHarborForLaunch.Value, "toggled on");
                    AssertTrue(screen.Groups["agent"].IsDirty, "dirty after the change");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    StubRequest put = stub.Last("PUT", "/api/v1/settings");
                    AssertEqual(true, put.BodyAs<ServerSettingsUpdateBody>().RequireHarborForLaunch, "value sent: " + put.Body);
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Agent settings saved"), "success toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "require_harbor_for_launch_absent", "Require Harbor for Launch is hidden and not sent when the server does not report it", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertFalse(screen.RequireHarborForLaunch.Visible, "hidden");
                    TuiCase.NotContains(host.Screen(), "Require Harbor for Launch", "no caption");
                    screen.Form.Scope.Focus(screen.HeartbeatInterval);
                    host.Press("ctrl+u").Type("45").Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    StubRequest put = stub.Last("PUT", "/api/v1/settings");
                    AssertFalse(JsonShape.HasPropertyAnywhere(put.Body, "RequireHarborForLaunch"), "not sent: " + put.Body);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "validation_blocks_save", "Out-of-range values and fail below warn block saving with the dashboard messages", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    screen.Form.Scope.Focus(screen.ImportMaxDepth);
                    host.Press("ctrl+u").Type("99");
                    AssertEqual("Must be a whole number from 1 to 16.", screen.ImportMaxDepth.FieldError, "range message");
                    TuiCase.Contains(host.Screen(), "Must be a whole number from 1 to 16.", "message shown");
                    host.Press("ctrl+s");
                    host.Pump();
                    AssertEqual(0, stub.CountFor("PUT", "/api/v1/settings"), "blocked");
                    screen.HealthFields["thresholds.behindWarn"].Value = "10";
                    screen.HealthFields["thresholds.behindFail"].Value = "5";
                    screen.Form.Scope.Focus(screen.HealthFields["thresholds.behindFail"]);
                    host.Screen();
                    TuiCase.Contains(host.Screen(), "Behind: fail at must be at least the warn value.", "cross message");
                    AssertFalse(screen.Groups["repositoryHealth"].CanSave(), "rh blocked");
                    host.Press("ctrl+s");
                    host.Pump();
                    AssertEqual(0, stub.CountFor("PUT", "/api/v1/settings"), "still blocked");
                    screen.HealthFields["intervalMinutes"].Value = "abc";
                    AssertEqual("Enter a whole number.", screen.HealthFields["intervalMinutes"].FieldError, "rh integer message");
                    screen.ConnectTimeout.Value = "1";
                    AssertEqual("Must be a whole number from 5 to 300.", screen.ConnectTimeout.FieldError, "remote range");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "retention_save", "Data Retention saves its group only when changed", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertFalse(screen.Groups["retention"].CanSave(), "clean group cannot save");
                    screen.Form.Scope.Focus(screen.RetentionJobs);
                    host.Press("ctrl+u").Type("60");
                    AssertTrue(screen.Groups["retention"].IsDirty, "dirty");
                    TuiCase.Contains(host.Screen(), "Unsaved changes", "dirty marker");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    StubRequest put = stub.Last("PUT", "/api/v1/settings");
                    ServerSettingsRetentionBody? retention = put.BodyAs<ServerSettingsUpdateBody>().Retention;
                    AssertNotNull(retention, "retention group sent: " + put.Body);
                    AssertEqual(60, retention!.JobRetentionDays, "job retention: " + put.Body);
                    AssertEqual(90, retention.ConversationArchiveAfterDays, "archive days: " + put.Body);
                    AssertTrue(host.WaitForText("Retention settings saved and applied."), "toast");
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Retention settings saved and applied."), "success toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "selection_save_sends_revision_only_for_its_group", "Captain selection saves the whole policy with the optimistic revision and nothing else", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertFalse(screen.Groups["usageSelection"].CanSave(), "clean group cannot save");
                    TuiCase.Contains(screen.SelectionNote.Text, "Observe", "mode explanation");
                    screen.Form.Scope.Focus(screen.SelectionReserve);
                    host.Press("ctrl+u").Type("12.5");
                    AssertTrue(screen.Groups["usageSelection"].IsDirty, "dirty");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    SettingsData sent = stub.LastBody<SettingsData>("PUT", "/api/v1/settings");
                    AssertNotNull(sent.UsageSelection, "selection group sent");
                    AssertEqual(12.5, sent.UsageSelection!.ReservePercent, "reserve");
                    AssertEqual(30.0, sent.UsageSelection.ComfortableHeadroomPercent, "unchanged values kept");
                    AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, sent.UsageSelection.Strategy, "strategy kept");
                    AssertEqual(7L, sent.ExpectedUsageSelectionRevision, "optimistic revision");
                    AssertNull(sent.UsageCapture, "other groups are not sent");
                    AssertTrue(host.PumpUntil(() => screen.Groups["usageSelection"].SaveButton.Label == "usageSelection.save"), "save label restored");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "runtime_logins_load_and_save", "Runtime Logins shows every setting from the server and saves the whole group with the switches", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertEqual("false", screen.LoginVerification.Value, "verification switch loaded");
                    AssertEqual("true", screen.LoginRenewal.Value, "renewal switch loaded");
                    AssertEqual("true", screen.LoginAdmiralTerminal.Value, "terminal switch loaded");
                    AssertEqual("90", screen.LoginVerifyInterval.Value, "interval loaded");
                    AssertEqual("12", screen.SelectionApiKeyWindow.Value, "API key window loaded");
                    TuiCase.Contains(screen.LoginKeyVariables.Value, "ClaudeCode=ANTHROPIC_API_KEY", "key variables loaded");
                    AssertFalse(screen.Groups["runtimeLogins"].CanSave(), "clean group cannot save");
                    screen.Form.Scope.Focus(screen.LoginVerifyInterval);
                    host.Press("ctrl+u").Type("120");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    SettingsData sent = stub.LastBody<SettingsData>("PUT", "/api/v1/settings");
                    AssertNotNull(sent.RuntimeLogins, "runtime logins sent");
                    AssertEqual(120, sent.RuntimeLogins!.VerifyIntervalMinutes, "interval");
                    AssertFalse(sent.RuntimeLogins.VerificationEnabled, "verification switch kept");
                    AssertTrue(sent.RuntimeLogins.AdmiralOpensSignInTerminal, "terminal switch kept");
                    AssertEqual("ANTHROPIC_API_KEY", sent.RuntimeLogins.Launch.ApiKeyVariables[AgentRuntimeEnum.ClaudeCode], "key variable kept");
                    AssertNull(sent.UsageSelection, "other groups are not sent");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "runtime_logins_validation", "Out-of-range minutes and a malformed key variable line block the Runtime Logins save", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    screen.Form.Scope.Focus(screen.LoginVerifyInterval);
                    host.Press("ctrl+u").Type("2");
                    AssertFalse(screen.Groups["runtimeLogins"].IsValid(), "below the 5 minute minimum");
                    host.Press("ctrl+u").Type("60");
                    screen.LoginKeyVariables.Value = "Nope=KEY";
                    AssertFalse(screen.Groups["runtimeLogins"].IsValid(), "unknown harness refused");
                    host.Screen();
                    TuiCase.Contains(screen.LoginCross.Text, "must start with a harness name", "inline message");
                    host.Press("ctrl+s");
                    host.Pump();
                    AssertEqual(0, stub.CountFor("PUT", "/api/v1/settings"), "nothing sent");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "selection_comfortable_must_exceed_reserve", "Comfortable headroom at or below the reserve is refused before any request", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    screen.Form.Scope.Focus(screen.SelectionReserve);
                    host.Press("ctrl+u").Type("40");
                    host.Press("ctrl+s");
                    host.Pump();
                    AssertEqual(0, stub.CountFor("PUT", "/api/v1/settings"), "nothing sent");
                    AssertFalse(screen.Groups["usageSelection"].IsValid(), "group invalid");
                    host.Screen();
                    TuiCase.Contains(screen.SelectionCross.Text, "Comfortable headroom must exceed the reserve", "inline cross-field message");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "failed_read_shows_the_servers_reason", "When the settings cannot be read the screen shows the reason the server gave", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    stub.Json("GET", "/api/v1/settings", "{\"Error\":\"Forbidden\",\"Message\":\"Only an administrator may read the settings\"}", HttpStatusCode.Forbidden);
                    screen.LoadData();
                    host.PumpUntil(() => screen.Banner.Length > 0, 5000);
                    TuiCase.Contains(screen.Banner, "Failed to load server settings.", "what failed");
                    TuiCase.Contains(screen.Banner, "Only an administrator may read the settings", "why");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "selection_environment_override_is_read_only", "An environment-supplied policy is shown read-only with the override note", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("GET", "/api/v1/settings", SettingsJson(null, true));
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertFalse(screen.Groups["usageSelection"].Editable, "read-only");
                    TuiCase.Contains(screen.SelectionNote.Text, "ARMADA_USAGE_SELECTION", "override note");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "ask_save", "Ask Armada shows the server's values, validates ranges, and saves the whole group keeping captain auto-approve", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertTrue(screen.AskReportResults.Value, "report results loaded");
                    AssertEqual("30", screen.AskHistoryTurns.Value, "history loaded");
                    AssertFalse(screen.Groups["ask"].CanSave(), "clean group cannot save");

                    screen.Form.Scope.Focus(screen.AskHistoryTurns);
                    host.Press("ctrl+u").Type("1");
                    AssertEqual("Must be a whole number from 2 to 200.", screen.AskHistoryTurns.FieldError, "range message");
                    host.Press("ctrl+s");
                    host.Pump();
                    AssertEqual(0, stub.CountFor("PUT", "/api/v1/settings"), "blocked while invalid");
                    host.Press("ctrl+u").Type("40");

                    screen.AskReportResults.SetValue(false, true);
                    AssertTrue(screen.Groups["ask"].IsDirty, "dirty");
                    screen.Form.Scope.Focus(screen.AskHistoryTurns);
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    StubRequest put = stub.Last("PUT", "/api/v1/settings");
                    ServerSettingsAskBody? ask = put.BodyAs<ServerSettingsUpdateBody>().Executives;
                    AssertNotNull(ask, "ask group sent: " + put.Body);
                    AssertEqual(false, ask!.ReportResultsOnCompletion, "report results off: " + put.Body);
                    AssertEqual(true, ask.NarrateMilestones, "narration kept: " + put.Body);
                    AssertEqual(40, ask.HistoryTurns, "history: " + put.Body);
                    AssertEqual(15, ask.TurnTimeoutMinutes, "whole group sent: " + put.Body);
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Executive settings saved and applied."), "success toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "conversation_captains", "The captains for conversations and disputes are shown in order with the server's warning, edited, and saved; a name that loads later is no change", () =>
            {
                StubHttpHandler stub = Stub();
                string settings = SettingsJson(null, false).Replace("\"TurnTimeoutMinutes\":15}", "\"TurnTimeoutMinutes\":15,\"ResumeSessions\":true,\"CaptainPriorities\":[{\"Runtime\":\"Codex\"},{\"CaptainId\":\"cpt_1\"}],\"PriorityExhaustion\":\"Wait\"},\"ExecutiveCaptainsWarning\":\"x\"", StringComparison.Ordinal);
                stub.Json("GET", "/api/v1/settings", settings);
                stub.On("PUT", "/api/v1/settings", body => StubHttpHandler.Response(HttpStatusCode.OK, settings));
                stub.Json("GET", "/api/v1/captains", StubHttpHandler.PageJson("[{\"Id\":\"cpt_1\",\"Name\":\"reviewer\",\"Runtime\":\"ClaudeCode\"}]"));
                stub.Page("/api/v1/model-endpoints/enumerate", "[]");
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertEqual(2, screen.AskCaptains.Items.Count, "both loaded");
                    AssertTrue(host.PumpUntil(() => screen.AskCaptains.Describe(screen.AskCaptains.Items[1]).Contains("reviewer", StringComparison.Ordinal), 5000), "the captain is shown by name");
                    AssertEqual("Codex", screen.AskCaptains.Describe(screen.AskCaptains.Items[0]), "the first entry");
                    AssertContains("No active captain matches this list", screen.AskCaptainsWarning.Text, "the warning");
                    AssertFalse(screen.Groups["ask"].IsDirty, "nothing changed yet");

                    screen.Form.Scope.Focus(screen.AskCaptains);
                    AssertTrue(screen.AskCaptains.MoveCurrent(true), "moved down");
                    screen.AskCaptainsExhaustion.SetValue("UseEligibleCaptain");
                    AssertTrue(screen.Groups["ask"].IsDirty, "changed");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    ServerSettingsAskBody ask = stub.Last("PUT", "/api/v1/settings").BodyAs<ServerSettingsUpdateBody>().Executives!;
                    AssertEqual("cpt_1", ask.CaptainPriorities![0].CaptainId, "the new order");
                    AssertEqual(AgentRuntimeEnum.Codex, ask.CaptainPriorities[1].Runtime, "and the other entry");
                    AssertEqual("UseEligibleCaptain", ask.PriorityExhaustion);
                    AssertEqual(true, ask.ResumeSessions, "a field the screen does not show is kept");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "backup_to_file", "Backup Now saves the server's ZIP to the chosen path", () =>
            {
                StubHttpHandler stub = Stub();
                byte[] zip = new byte[] { 0x50, 0x4b, 0x03, 0x04, 1, 2, 3 };
                stub.On("GET", "/api/v1/backup", b =>
                {
                    HttpResponseMessage r = new HttpResponseMessage(HttpStatusCode.OK);
                    r.Content = new ByteArrayContent(zip);
                    r.Content.Headers.ContentDisposition = new System.Net.Http.Headers.ContentDispositionHeaderValue("attachment") { FileName = "armada-backup-test.zip" };
                    return r;
                });
                string dir = Path.Combine(Path.GetTempPath(), "armada-tui-backup-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                string target = Path.Combine(dir, "saved.zip");
                try
                {
                    using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                    {
                        screen.BackupButtons!.Buttons[0].Press();
                        AssertTrue(host.WaitForText("File path"), "path prompt");
                        TuiCase.Contains(host.Screen(), "armada-backup-test.zip", "server file name suggested");
                        host.Press("ctrl+u").Type(target).Press("ctrl+s");
                        AssertTrue(host.PumpUntil(() => File.Exists(target)), "file written");
                        AssertTrue(File.ReadAllBytes(target).SequenceEqual(zip), "bytes");
                        AssertTrue(host.WaitForText("Backup saved to"), "toast");
                        AssertTrue(TuiToasts.WaitForSuccess(host, "Backup saved to"), "success toast");
                    }
                }
                finally
                {
                    try { Directory.Delete(dir, true); } catch (Exception) { }
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "restore_from_file", "Restore reads the chosen file, confirms, then posts it", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("POST", "/api/v1/restore", "{\"Success\":true}");
                string file = Path.Combine(Path.GetTempPath(), "armada-tui-restore-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".zip");
                File.WriteAllText(file, "ZIPDATA");
                try
                {
                    using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                    {
                        screen.BackupButtons!.Buttons[1].Press();
                        AssertTrue(host.WaitForText("File path"), "open prompt");
                        host.Type(file).Press("ctrl+s");
                        AssertTrue(host.WaitForText("Restore the database from"), "confirm");
                        AssertEqual(0, stub.CountFor("POST", "/api/v1/restore"), "not before confirm");
                        host.Press("y");
                        AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/restore") == 1), "posted");
                        AssertEqual("ZIPDATA", stub.Last("POST", "/api/v1/restore").Body, "file bytes posted");
                        AssertTrue(host.WaitForText("Restore completed successfully."), "toast");
                        AssertTrue(TuiToasts.WaitForSuccess(host, "Restore completed successfully."), "success toast");
                    }
                }
                finally
                {
                    try { File.Delete(file); } catch (Exception) { }
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "rebuild_log", "Rebuild confirms, shows the build log, and stops polling when done", () =>
            {
                StubHttpHandler stub = Stub();
                int polls = 0;
                stub.Json("POST", "/api/v1/server/rebuild", "{\"Status\":\"Building\",\"Slot\":\"slot-2\",\"Log\":\"restore packages\\n\"}");
                stub.On("GET", "/api/v1/server/rebuild/status", b =>
                {
                    int n = Interlocked.Increment(ref polls);
                    string json = n < 3
                        ? "{\"Status\":\"Building\",\"Slot\":\"slot-2\",\"Log\":\"restore packages\\ncompiling\\n\"}"
                        : "{\"Status\":\"Succeeded\",\"Slot\":\"slot-2\",\"PreviousSlot\":\"slot-1\",\"Log\":\"restore packages\\ncompiling\\npublished slot-2\\n\"}";
                    return StubHttpHandler.Response(HttpStatusCode.OK, json);
                });
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    screen.RebuildPollIntervalMs = 30;
                    AssertTrue(host.PumpUntil(() => screen.BranchPicker.Options.Count == 3), "branches loaded: " + String.Join(",", stub.Requests));
                    AssertEqual("main", screen.BuildRef.Value, "default branch preselected as ref");
                    screen.ActionRows[1].Buttons[0].Press();
                    AssertTrue(host.WaitForText("Rebuild the Admiral from source"), "confirm");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/server/rebuild") == 1), "rebuild posted");
                    AssertTrue(stub.Last("POST", "/api/v1/server/rebuild").BodyAs<RebuildRequest>().Ref == "main", "ref sent");
                    AssertTrue(host.WaitForText("published slot-2", 5000), "final log shown");
                    AssertTrue(host.PumpUntil(() => !screen.RebuildPolling), "polling stopped");
                    int after = polls;
                    Thread.Sleep(150);
                    host.Pump();
                    AssertEqual(after, polls, "no polls after done");
                    TuiScreenDump.Write("server-rebuild-log", host.Screen());
                    host.Press("esc");
                    AssertTrue(screen.ActionRows[1].Buttons[2].Visible, "Roll Back offered after success");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "actions_confirm", "Restart, stop, and factory reset call the server only after confirming", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("POST", "/api/v1/server/restart", "{}");
                stub.Json("POST", "/api/v1/server/stop", "{}");
                stub.Json("POST", "/api/v1/server/reset", "{}");
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    screen.ActionRows[0].Buttons[2].Press();
                    AssertTrue(host.WaitForText("Restart the Admiral server?"), "restart confirm");
                    host.Press("n");
                    host.Pump();
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/server/restart"), "cancelled");
                    screen.ActionRows[0].Buttons[2].Press();
                    AssertTrue(host.WaitForText("Restart the Admiral server?"), "restart confirm again");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/server/restart") == 1), "restart sent");

                    screen.ActionRows[2].Buttons[0].Press();
                    AssertTrue(host.WaitForText("This will shut down everything."), "stop confirm");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/server/stop"), "stop waits");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/server/stop") == 1), "stop sent");

                    screen.ActionRows[2].Buttons[1].Press();
                    AssertTrue(host.WaitForText("Factory reset will delete ALL data"), "reset confirm");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/server/reset"), "reset waits");
                    host.Press("esc");
                    host.Pump();
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/server/reset"), "reset cancelled");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "proxy_mode_blocks", "Through Armada.Proxy, local-only actions and settings are blocked", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("GET", "/proxy-api/v1/session/context", "{\"IsAuthenticated\":true,\"SelectedInstanceId\":\"inst_remote\"}");
                stub.Json("POST", "/api/v1/server/restart", "{}");
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertTrue(host.PumpUntil(() => screen.ProxyMode), "proxy mode");
                    AssertTrue(host.WaitForText("connected through Armada.Proxy for inst_remote"), "banner");
                    host.Screen();
                    AssertFalse(screen.ActionRows[0].Buttons[2].Enabled, "restart disabled");
                    AssertFalse(screen.BackupButtons!.Buttons[1].Enabled, "restore disabled");
                    AssertTrue(screen.BackupButtons!.Buttons[0].Enabled, "backup allowed");
                    AssertTrue(screen.ActionRows[0].Buttons[1].Enabled, "health check allowed");
                    screen.ActionRows[0].Buttons[2].Press();
                    host.Pump();
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/server/restart"), "no restart");
                    AssertFalse(screen.AdmiralPort.CanFocus, "settings locked");
                    AssertFalse(screen.Groups["server"].CanSave(), "save blocked");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "tenant_admin_gating", "A tenant admin does not get backup, server actions, or repository health editing", () =>
            {
                StubHttpHandler stub = Stub();
                stub.On("GET", "/api/v1/whoami", b => StubHttpHandler.Response(HttpStatusCode.OK,
                    "{\"Tenant\":{\"Id\":\"ten_default\",\"Name\":\"Default Tenant\",\"Active\":true},\"User\":{\"Id\":\"usr_ta\",\"TenantId\":\"ten_default\",\"Email\":\"ta@armada\",\"IsAdmin\":false,\"IsTenantAdmin\":true,\"Active\":true}}"));
                using (TuiTestHost host = Open(stub, out ServerSettingsScreen screen))
                {
                    AssertNull(screen.BackupButtons, "no backup");
                    AssertEqual(0, screen.ActionRows.Count, "no server actions");
                    List<string> sections = screen.Form.Rows.Where(r => r.IsSection).Select(r => r.Label).ToList();
                    AssertFalse(sections.Contains("Database Backup"), "backup section hidden");
                    AssertFalse(sections.Contains("Server Actions"), "actions section hidden");
                    AssertTrue(screen.Form.Rows.Any(r => r.Field is TextBlock tb && tb.Text == "Only administrators can change these settings."), "rh note");
                    AssertFalse(screen.HealthFields["intervalMinutes"].CanFocus, "rh read-only");
                    AssertFalse(screen.Groups["repositoryHealth"].CanSave(), "rh save blocked");
                    AssertTrue(screen.Groups["server"].Editable, "other groups editable");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI Settings: Server tab", cases: cases);
        }

        internal static string SettingsJson(bool? requireHarborForLaunch, bool environmentOverride)
        {
            string settings = "{\"AdmiralPort\":7890,\"McpPort\":7891,\"MaxCaptains\":12,\"HeartbeatIntervalSeconds\":30,\"StallThresholdMinutes\":10,"
                + "\"LandingMode\":\"PullRequest\","
                + "\"DataDirectory\":\"/data/armada\",\"DatabasePath\":\"/data/armada/armada.db\",\"LogDirectory\":\"/data/armada/logs\",\"DocksDirectory\":\"/data/armada/docks\",\"ReposDirectory\":\"/data/armada/repos\","
                + "\"SelfVesselId\":\"vsl_self\",\"RebuildSlotRetentionCount\":3,"
                + (requireHarborForLaunch.HasValue ? "\"RequireHarborForLaunch\":" + (requireHarborForLaunch.Value ? "true" : "false") + "," : "")
                + "\"RemoteControl\":{\"Enabled\":false,\"TunnelUrl\":\"https://proxy.example/tunnel\",\"Password\":\"armadaadmin\",\"ConnectTimeoutSeconds\":15,\"HeartbeatIntervalSeconds\":30,\"ReconnectBaseDelaySeconds\":5,\"ReconnectMaxDelaySeconds\":60,\"AllowInvalidCertificates\":false},"
                + "\"Import\":{\"AllowedRoots\":[\"/src\",\"/work\"],\"MaxDepth\":6,\"ExcludedDirectoryNames\":[\"bin\",\"obj\"],\"InlineBatchLimit\":25,\"CategorizationTimeoutMinutes\":20},"
                + "\"FleetActions\":{\"MaxConcurrency\":8,\"DefaultTimeoutSeconds\":300,\"MaxOutputBytes\":65536,\"RunRetentionDays\":30},"
                + "\"RepositoryHealth\":{\"IntervalMinutes\":360,\"MaxConcurrency\":4,\"FetchBeforeEvaluate\":true,\"DependencyMaxAgeHours\":24,\"DependencyCommandTimeoutSeconds\":120,\"StaleBranchDays\":90,\"MissionWindowDays\":7,"
                + "\"ScoredCriteria\":[\"GitDivergence\",\"WorkingTree\",\"Branches\",\"Dependencies\"],\"Thresholds\":{\"BehindWarn\":1,\"BehindFail\":21,\"StaleBranchWarn\":4,\"StaleBranchFail\":11,\"MissionFailureWarn\":1,\"MissionFailureFail\":3}},"
                + "\"Retention\":{\"ConversationArchiveAfterDays\":90,\"ConversationDeleteAfterDays\":0,\"JobRetentionDays\":45,\"ImportBatchRetentionDays\":90},"
                + "\"Executives\":{\"HistoryTurns\":30,\"TrackerIntervalSeconds\":5,\"NarrateMilestones\":true,\"ReportResultsOnCompletion\":true,\"NarrationTimeoutSeconds\":60,\"TurnTimeoutMinutes\":15}}";
            return settings.Substring(0, settings.Length - 1) + "," + SelectionJson(environmentOverride) + "}";
        }

        private static string SelectionJson(bool environmentOverride)
            => "\"UsageSelection\":{\"Strategy\":\"MostRemainingAllowance\",\"Mode\":\"Observe\",\"UnknownUsageBehavior\":\"AllowDeprioritized\",\"ReservePercent\":10,"
                + "\"ComfortableHeadroomPercent\":30,\"PerAttemptReservationPercent\":2,\"MaximumFreshnessSeconds\":900,\"UnknownRetrySeconds\":60,\"ProviderCooldownSeconds\":60,"
                + "\"SettlementLagSeconds\":60,\"MaximumUnsettledSeconds\":3600,\"DecisionRetentionDays\":90,\"MaximumCandidates\":1000,\"ApiKeyWindowHours\":12},\"UsageSelectionRevision\":7,"
                + "\"RuntimeLogins\":{\"ManagedRoot\":\"/srv/armada/logins\",\"VerificationEnabled\":false,\"RenewalEnabled\":true,\"VerifyIntervalMinutes\":90,\"ProbeTimeoutSeconds\":20,"
                + "\"ExpiryWarningDays\":7,\"IdentityDisplay\":\"Masked\",\"AdmiralOpensSignInTerminal\":true,\"RenewalLeadMinutes\":30,\"UsageRefreshMinutes\":15,"
                + "\"Launch\":{\"InheritedCredentialVariables\":[\"AWS_PROFILE\"],\"ApiKeyFileName\":\"armada-api-key\",\"MaxApiKeyFileBytes\":65536,\"ApiKeyVariables\":{\"ClaudeCode\":\"ANTHROPIC_API_KEY\",\"Codex\":\"OPENAI_API_KEY\"},\"GeminiForceFileStorage\":true},"
                + "\"AntigravityMinimumVersion\":\"1.5.7\",\"AntigravityKnownGoodVersions\":[\"1.5.7\",\"1.5.18\"],\"AntigravityProbeTimeoutSeconds\":5},"
                + "\"UsageSelectionCapabilities\":{\"EnforcementAvailable\":true,\"AppliedLive\":true,\"EnvironmentOverride\":" + (environmentOverride ? "true" : "false") + "}";

        private static TuiTestHost Open(StubHttpHandler stub, out ServerSettingsScreen screen)
        {
            TuiTestHost host = TuiCase.SignedIn(160, 50, "/server?tab=server", stub);
            ServerSettingsScreen? found = null;
            host.PumpUntil(() =>
            {
                ScreenBase? s = host.Tui.Shell.Screen;
                if (s is HubScreen hub) s = hub.Content;
                found = s as ServerSettingsScreen;
                return found != null && found.Settings != null && found.Health != null;
            }, 5000);
            if (found == null) throw new AssertionException("ServerSettingsScreen did not open");
            host.PumpUntil(() => found.SelfVessel.Options.Count > 1, 2000);
            host.Pump();
            screen = found;
            return host;
        }

        internal static StubHttpHandler Stub()
        {
            return Stub(null);
        }

        internal static StubHttpHandler Stub(bool? requireHarborForLaunch)
        {
            StubHttpHandler stub = TuiFixtures.SignedInServer();
            stub.Json("GET", "/api/v1/status/health", "{\"Status\":\"healthy\",\"Version\":\"0.9.0\",\"Uptime\":\"1.02:03:04\",\"Timestamp\":\"2026-10-04T10:00:00Z\",\"StartUtc\":\"2026-10-03T08:00:00Z\",\"Ports\":{\"Admiral\":7890,\"Mcp\":7891},\"RemoteTunnel\":{\"Enabled\":false,\"State\":\"Disabled\"}}");
            string settings = SettingsJson(requireHarborForLaunch, false);
            stub.Json("GET", "/api/v1/settings", settings);
            stub.On("PUT", "/api/v1/settings", body => StubHttpHandler.Response(HttpStatusCode.OK, settings));
            stub.Json("GET", "/api/v1/vessels", "{\"Objects\":[{\"Id\":\"vsl_self\",\"Name\":\"armada\"},{\"Id\":\"vsl_2\",\"Name\":\"other\"}],\"TotalRecords\":2}");
            stub.Json("POST", "/api/v1/vessels/vsl_self/branches/enumerate", "{\"VesselId\":\"vsl_self\",\"DefaultBranch\":\"main\",\"MaxResults\":1000,\"TotalRecords\":2,\"Objects\":[{\"Name\":\"main\",\"IsDefault\":true},{\"Name\":\"dev\"}]}");
            return stub;
        }
    }
}
