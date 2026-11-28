namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui.Build;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// UX pass 1 (ML-14.2, ML-15.5) text captures of the runtime login surfaces at 80x24 and 120x40: the Logins list, a
    /// login's page and its sign-in commands, the captain form's login picker, the Dispatch target selector in Login and
    /// Lowest usage modes with the live preview, and Account Limits grouped by login. Every frame is checked for the
    /// whole account text (no wrapped or cut email) and for ASCII status markers that read without color. When
    /// ARMADA_TUI_UX_DIR is set the frames are written there as ASCII (<c>docs/runtime-logins/ux-pass-1/tui</c>).
    /// </summary>
    public sealed class TuiUxCaptureSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.UxCaptures";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                string suffix = width + "x" + height;

                cases.Add(TuiCase.Sync(Suite, "logins_list_" + suffix, "Logins list at " + suffix + ": accounts whole, status words with markers", () =>
                {
                    using (TuiTestHost host = TuiCase.SignedIn(width, height, "/captains?tab=logins", RuntimeLoginFixtures.Stub()))
                    {
                        AssertTrue(host.WaitForText("foundation@example.org"), "rows\n" + host.Screen());
                        host.PumpUntil(() => host.Screen().Contains("Signed in", StringComparison.Ordinal), 2000);
                        string frame = Save(host, "logins-list-" + suffix);
                        WholeAccounts(frame);
                        TuiCase.Contains(frame, "+ Signed in", "marker and words");
                        TuiCase.Contains(frame, "! Signed out", "warning marker and words");
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "login_detail_" + suffix, "Login page at " + suffix + ": status in words, next step, actions", () =>
                {
                    using (TuiTestHost host = TuiCase.SignedIn(width, height, "/captains/logins/rlg_work", RuntimeLoginFixtures.Stub()))
                    {
                        AssertTrue(host.WaitForText("work@example.net"), "detail\n" + host.Screen());
                        host.PumpUntil(() => host.Screen().Contains("Verify", StringComparison.Ordinal), 2000);
                        string frame = Save(host, "login-detail-" + suffix);
                        TuiCase.Contains(frame, "Signed out", "status words");
                        TuiCase.NotContains(frame, "SignedOut", "no raw enum");
                        host.Press("i");
                        host.PumpUntil(() => host.Screen().Contains("CLAUDE_CONFIG_DIR", StringComparison.Ordinal), 2000);
                        string signIn = Save(host, "login-sign-in-" + suffix);
                        TuiCase.Contains(signIn, "CLAUDE_CONFIG_DIR=~/.armada/logins/work claude", "whole command");
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "captain_form_login_" + suffix, "Captain form login picker at " + suffix, () =>
                {
                    StubHttpHandler stub = TuiBuildCaptainsSuite.Stub();
                    stub.Json("GET", "/api/v1/captains", "{\"Success\":true,\"Objects\":[" +
                        "{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\",\"LoginId\":\"rlg_personal\",\"Login\":{\"Id\":\"rlg_personal\",\"Name\":\"personal\",\"Runtime\":\"ClaudeCode\",\"HostName\":\"Admiral\",\"AccountEmail\":\"personal@example.com\",\"Status\":\"SignedIn\",\"Active\":true}}]," +
                        "\"TotalRecords\":1}");
                    stub.Json("GET", "/api/v1/runtime-logins", RuntimeLoginFixtures.List());
                    using (TuiTestHost host = TuiCase.SignedIn(width, height, "/captains", stub))
                    {
                        AssertTrue(host.WaitForText("claude-1"), "captains\n" + host.Screen());
                        host.Press("home");
                        host.Press("e");
                        AssertTrue(host.WaitForText("Edit Captain"), "form");
                        OpsFormDialog dialog = (OpsFormDialog)host.App.Modals.Top!;
                        SelectField<string> login = (SelectField<string>)dialog.Form.Rows.First(r => r.Label == "Runtime login").Field!;
                        AssertTrue(host.PumpUntil(() => login.Options.Any(o => o.Value == "rlg_foundation")), "logins loaded");
                        dialog.Form.Scope.Focus(login);
                        host.Pump();
                        Save(host, "captain-form-login-" + suffix);
                        host.Press("enter");
                        host.Pump();
                        string picker = Save(host, "captain-form-login-picker-" + suffix);
                        TuiCase.Contains(picker, "foundation (foundation@example.org)", "login with account in the picker");
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "dispatch_target_" + suffix, "Dispatch target selector at " + suffix + " in Login and Lowest usage modes with the preview", () =>
                {
                    StubHttpHandler stub = TuiOpsPlanningSuite.Stub();
                    stub.Json("GET", "/api/v1/runtime-logins", RuntimeLoginFixtures.List());
                    CaptainSelectionPreview preview = new CaptainSelectionPreview { ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom, ActualCaptainId = "cpt_1", SelectedLoginId = "rlg_personal",
                        SelectedAvailablePercent = 62, CandidateCount = 3, EligibleCount = 2, EvaluatedUtc = DateTime.UtcNow };
                    stub.Json("POST", "/api/v1/captain-selection/preview", ArmadaJson.Serialize(preview));
                    using (TuiTestHost host = TuiCase.SignedIn(width, height, "/dispatch", stub))
                    {
                        AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is HubScreen h && h.Content is DispatchScreen), "dispatch");
                        DispatchScreen screen = (DispatchScreen)((HubScreen)host.Tui.Shell.Screen!).Content;
                        AssertTrue(host.PumpUntil(() => screen.Target.Logins.Count == 4), "logins loaded");
                        screen.Target.PreviewDelayMilliseconds = 0;
                        screen.Target.SelectMode(CaptainTargetModeEnum.LowestUsage);
                        screen.Form.Scope.Focus(screen.Target.Runtime);
                        AssertTrue(host.PumpUntil(() => screen.Target.LastPreview != null), "preview ran");
                        host.Pump();
                        string lowest = Save(host, "dispatch-target-lowest-usage-" + suffix);
                        TuiCase.Contains(lowest, "Claude Code", "runtime by name");
                        TuiCase.Contains(screen.Target.PreviewLine.Text, "2 of 3 matching captains can run it now", "counts in the preview");
                        screen.Target.SelectMode(CaptainTargetModeEnum.Login);
                        screen.Form.Scope.Focus(screen.Target.Login);
                        host.Press("enter");
                        host.Pump();
                        string picker = Save(host, "dispatch-target-login-picker-" + suffix);
                        TuiCase.Contains(picker, "foundation@example.org", "login accounts in the picker");
                        TuiCase.NotContains(picker, "SignedIn", "status in words");
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "usage_limits_by_login_" + suffix, "Account Limits grouped by login at " + suffix, () =>
                {
                    StubHttpHandler stub = RuntimeLoginFixtures.Stub();
                    stub.Json("GET", "/api/v1/captains", "{\"Success\":true,\"Objects\":[" +
                        "{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\",\"LoginId\":\"rlg_personal\",\"Login\":{\"Id\":\"rlg_personal\",\"Name\":\"personal\",\"HostName\":\"Admiral\",\"AccountEmail\":\"personal@example.com\",\"Status\":\"SignedIn\"}}," +
                        "{\"Id\":\"cpt_9\",\"Name\":\"claude-9\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\"}],\"TotalRecords\":2}");
                    stub.Json("GET", "/api/v1/usage/latest", "{\"Objects\":[" +
                        "{\"HostId\":\"host-unbound\",\"Provider\":\"anthropic\",\"LoginId\":null,\"Status\":\"Ok\",\"CapturedUtc\":\"2026-11-01T00:00:00Z\",\"CaptainIds\":[\"cpt_9\"],\"Windows\":[{\"name\":\"five_hour\",\"usedPercent\":10}]}," +
                        "{\"HostId\":\"host-bound\",\"Provider\":\"anthropic\",\"LoginId\":\"rlg_personal\",\"Status\":\"Ok\",\"CapturedUtc\":\"2026-11-01T00:00:00Z\",\"CaptainIds\":[\"cpt_1\"],\"Windows\":[{\"name\":\"five_hour\",\"usedPercent\":40}]}],\"TotalPages\":1}");
                    using (TuiTestHost host = TuiCase.SignedIn(width, height, "/activity?source=usage-limits", stub))
                    {
                        AssertTrue(host.PumpUntil(() => host.Screen().Contains("personal@example.com", StringComparison.Ordinal), 3000), "login group\n" + host.Screen());
                        host.Pump();
                        string frame = Save(host, "usage-limits-by-login-" + suffix);
                        WholeAccounts(frame);
                        // Snapshots carry the login they were captured under (UX2-T19), as a 1.6.0 Admiral sends them.
                        int bound = frame.IndexOf("Login: personal (personal@example.com), Admiral", StringComparison.Ordinal);
                        int hostDefault = frame.IndexOf("Host default login", StringComparison.Ordinal);
                        AssertTrue(bound >= 0 && hostDefault > bound, "grouped by login, host default last\n" + frame);
                    }
                }));
            }

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI UX pass 1 captures", cases: cases);
        }

        /// <summary>
        /// Write the current frame as ASCII to ARMADA_TUI_UX_DIR when set, and return it.
        /// </summary>
        internal static string Save(TuiTestHost host, string name)
        {
            string frame = host.Screen();
            string? dir = Environment.GetEnvironmentVariable("ARMADA_TUI_UX_DIR");
            if (!String.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir!);
                string[] lines = Armada.Tui.Theming.AsciiGlyphs.Transliterate(frame).Replace("\r\n", "\n").Split('\n');
                File.WriteAllText(Path.Combine(dir!, name + ".txt"), String.Join("\n", lines.Select(l => l.TrimEnd())).TrimEnd('\n') + "\n");
            }

            return frame;
        }

        private static void WholeAccounts(string frame)
        {
            foreach (string line in frame.Split('\n'))
            {
                int at = line.IndexOf("@example", StringComparison.Ordinal);
                if (at < 0) continue;
                string tail = line.Substring(at);
                AssertTrue(tail.StartsWith("@example.com", StringComparison.Ordinal) || tail.StartsWith("@example.org", StringComparison.Ordinal) || tail.StartsWith("@example.net", StringComparison.Ordinal),
                    "account cut or wrapped: " + line);
            }
        }
    }
}
