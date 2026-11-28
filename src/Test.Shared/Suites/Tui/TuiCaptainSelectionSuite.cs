namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Ask;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The mission screen's Captain Selection tab: summary and comparison rendering, panel keys in the status bar only
    /// while focused, history paging and filtering, opening a historical decision, read-only preview, the administrator
    /// recovery form (revision, reason, conflict), and reload on a matching captain-selection.changed event.
    /// </summary>
    public sealed class TuiCaptainSelectionSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.CaptainSelection";
        private const string MissionId = "msn_select";
        private const string Base = "/api/v1/missions/" + MissionId + "/captain-selection";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "tab_renders_summary_and_comparison", "The tab shows mode, strategy, selected captain, models, recovery and the comparison", () =>
            {
                StubHttpHandler stub = Stub(canManage: false);
                using (TuiTestHost host = TuiCase.SignedIn(180, 60, "/missions/" + MissionId, stub))
                {
                    MissionScreen screen = OpenSelection(host);
                    AssertTrue(host.WaitForText("Compare captains"), "comparison section\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Enforce", "mode");
                    TuiCase.Contains(frame, "Lowest usage", "strategy in the words every surface uses");
                    TuiCase.NotContains(frame, "Most remaining allowance", "no second name for the strategy");
                    TuiCase.Contains(frame, "Alpha captain", "selected captain");
                    TuiCase.Contains(frame, "opus-4", "intended model");
                    TuiCase.Contains(frame, "Beta captain / sonnet", "second candidate");
                    TuiCase.Contains(frame, "Fallback allowed", "recovery record");
                    TuiCase.Contains(frame, "Other captains considered but not listed: 812", "omitted candidate total");
                    TuiCase.Contains(frame, "Usage is too old to authorize a known allowance.", "omitted candidate reason");
                    AssertNotNull(screen.Selection.Detail, "decision detail loaded");
                    AssertTrue(stub.Saw("GET", "/api/v1/captain-selection-decisions/csd_current"), "the current attempt is opened");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "tab_visible_at_120x40", "At 120x40 the Captain Selection tab shows in the tab strip, two ] presses from Overview (UX2-T16)", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions/" + MissionId, Stub(canManage: false)))
                {
                    AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is MissionScreen m && m.Mission != null), "mission loaded\n" + host.Screen());
                    MissionScreen screen = (MissionScreen)host.Tui.Shell.Screen!;
                    TuiCase.Contains(host.Screen(), "Captain Selection", "tab label on screen without scrolling the tab strip");
                    host.Press("]");
                    host.Press("]");
                    AssertTrue(ReferenceEquals(screen.CurrentPanel, screen.Selection), "third tab is Captain Selection\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "keys_only_while_focused_and_recovery_needs_admin", "Selection keys appear only on the tab; a viewer gets no recovery key", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(220, 60, "/missions/" + MissionId, Stub(canManage: false)))
                {
                    AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is MissionScreen m && m.Mission != null), "mission loaded");
                    TuiCase.NotContains(Status(host), "h Selection history", "overview: no selection keys");
                    OpenSelection(host);
                    string status = Status(host);
                    foreach (string hint in new[] { "c Compare captains", "h Selection history", "v Preview current selection", "j JSON", "g Refresh" })
                        TuiCase.Contains(status, hint, "hint " + hint);
                    TuiCase.NotContains(status, "a Recovery permissions", "viewers cannot manage recovery");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "history_filter_and_open_decision", "h pages history, f filters by outcome, Enter opens the highlighted decision", () =>
            {
                StubHttpHandler stub = Stub(canManage: false);
                using (TuiTestHost host = TuiCase.SignedIn(180, 60, "/missions/" + MissionId, stub))
                {
                    MissionScreen screen = OpenSelection(host);
                    host.Press("h");
                    AssertTrue(host.PumpUntil(() => screen.Selection.History != null), "history loaded");
                    AssertTrue(host.WaitForText("Selection history"), "history section");
                    TuiCase.Contains(host.Screen(), "Waiting", "waiting history row (no selected captain)");
                    TuiCase.Contains(host.Screen(), "> ", "highlighted row marker");
                    host.Press("f");
                    AssertTrue(host.PumpUntil(() => stub.Saw("GET", Base + "/history", r => r.Query.Contains("outcome=Admitted"))), "filter sent before paging");
                    host.Press("down").Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.Saw("GET", "/api/v1/captain-selection-decisions/csd_old")), "historical decision opened");
                    AssertEqual(MissionSelectionViewEnum.Comparison, screen.Selection.View);
                    AssertTrue(host.WaitForText("Latest retained decision"), "an opened historical decision is labeled as not current");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "preview_is_read_only", "v posts the read-only preview and shows its reason", () =>
            {
                StubHttpHandler stub = Stub(canManage: false);
                using (TuiTestHost host = TuiCase.SignedIn(180, 60, "/missions/" + MissionId, stub))
                {
                    MissionScreen screen = OpenSelection(host);
                    host.Press("v");
                    AssertTrue(host.PumpUntil(() => screen.Selection.Preview != null), "preview loaded");
                    AssertEqual(1, stub.CountFor("POST", Base + "/preview"));
                    AssertTrue(host.WaitForText("Preview current selection"), "preview section");
                    AssertFalse(stub.Saw("POST", Base + "/recovery"), "preview never mutates");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "recovery_form_sends_revision_and_reason", "a opens recovery permissions; save posts the expected revision, flags and reason", () =>
            {
                StubHttpHandler stub = Stub(canManage: true);
                stub.Json("POST", Base + "/recovery", ArmadaJson.Serialize(new UsageSelectionRecovery { Id = "ura_2", MissionId = MissionId, ActorUserId = "usr_admin",
                    Reason = "Operator approved", AllowFallback = true, ReserveException = true, Revision = 4, CreatedUtc = DateTime.UtcNow }));
                using (TuiTestHost host = TuiCase.SignedIn(180, 60, "/missions/" + MissionId, stub))
                {
                    OpenSelection(host);
                    TuiCase.Contains(Status(host), "a Recovery permissions", "administrators see the recovery key");
                    host.Press("a");
                    AssertTrue(host.WaitForText("Allow soft-reserve exception"), "recovery form\n" + host.Screen());
                    host.Press("tab").Press("space");
                    host.Press("tab").Type("Operator approved");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", Base + "/recovery") == 1), "recovery posted");
                    UsageSelectionRecoveryRequest sent = stub.LastBody<UsageSelectionRecoveryRequest>("POST", Base + "/recovery");
                    AssertEqual(3, sent.ExpectedRevision, "optimistic revision of the shown record");
                    AssertTrue(sent.AllowFallback, "existing fallback kept");
                    AssertTrue(sent.ReserveException, "reserve toggled on");
                    AssertEqual("Operator approved", sent.Reason);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "reloads_only_for_matching_selection_event", "A captain-selection.changed event for this mission reloads the tab; others are ignored", () =>
            {
                StubHttpHandler stub = Stub(canManage: false);
                using (TuiTestHost host = TuiCase.SignedIn(180, 60, "/missions/" + MissionId, stub))
                {
                    MissionScreen screen = OpenSelection(host);
                    int before = stub.CountFor("GET", Base);
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("captain-selection.changed", "{\"missionId\":\"msn_other\",\"outcome\":\"Waiting\"}"));
                    host.Pump();
                    AssertEqual(before, stub.CountFor("GET", Base), "another mission's event is ignored");
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("captain-selection.changed", "{\"missionId\":\"" + MissionId + "\",\"decisionId\":\"csd_new\",\"outcome\":\"Admitted\"}"));
                    AssertTrue(host.PumpUntil(() => stub.CountFor("GET", Base) > before), "matching event reloads the summary");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "target_modes_build_targets", "Default sends no target; each mode builds its CaptainTarget; Strict follows the mode", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions", TuiFixtures.SignedInServer()))
                {
                    CaptainTargetSelector selector = new CaptainTargetSelector(host.Tui.Context, null, false);
                    selector.SetCaptains(new List<Captain> { new Captain { Id = "cpt_alpha", Name = "Alpha captain", Runtime = AgentRuntimeEnum.ClaudeCode } });
                    selector.SetLogins(new List<RuntimeLogin> { Login() });
                    AssertEqual(CaptainTargetModeEnum.Default, selector.Mode.Value, "Default routing is the default");
                    AssertNull(selector.Build(), "Default routing builds no target");
                    AssertFalse(selector.Strict.Value, "Default is not strict");

                    selector.SelectMode(CaptainTargetModeEnum.Captain);
                    AssertFalse(selector.Strict.Value, "This captain is not strict by default");
                    AssertNull(selector.Build(), "no captain chosen yet");
                    AssertNotNull(selector.Validate(), "a captain is required");
                    selector.Captain.Choose(selector.Captain.Options.First(o => o.Value == "cpt_alpha"));
                    CaptainTarget captain = selector.Build()!;
                    AssertEqual(CaptainTargetKindEnum.Captain, captain.Kind);
                    AssertEqual("cpt_alpha", captain.CaptainId);
                    captain.Validate();

                    selector.SelectMode(CaptainTargetModeEnum.Login);
                    AssertTrue(selector.Strict.Value, "Any on login is strict by default");
                    selector.Login.Choose(selector.Login.Options.First(o => o.Value == "rlg_found"));
                    CaptainTarget login = selector.Build()!;
                    AssertEqual(CaptainTargetKindEnum.Login, login.Kind);
                    AssertEqual("rlg_found", login.LoginId);
                    AssertTrue(login.Strict, "strict sent");
                    login.Validate();

                    selector.SelectMode(CaptainTargetModeEnum.Runtime);
                    AssertTrue(selector.Strict.Value, "Any of runtime is strict by default");
                    selector.Runtime.Choose(selector.Runtime.Options.First(o => o.Value == "Codex"));
                    selector.Model.Value = "gpt-5";
                    selector.Strategy.Choose(selector.Strategy.Options.First(o => o.Value == "MostUsedAllowance"));
                    selector.Strict.SetValue(false);
                    CaptainTarget runtime = selector.Build()!;
                    AssertEqual(CaptainTargetKindEnum.Runtime, runtime.Kind);
                    AssertEqual(AgentRuntimeEnum.Codex, runtime.Runtime);
                    AssertEqual("gpt-5", runtime.Model);
                    AssertEqual(CaptainSelectionStrategyEnum.MostUsedAllowance, runtime.Strategy);
                    AssertFalse(runtime.Strict, "Strict can be turned off");
                    runtime.Validate();

                    selector.SelectMode(CaptainTargetModeEnum.LowestUsage);
                    AssertTrue(selector.Strict.Value, "Lowest usage turns Strict back on");
                    AssertFalse(selector.Strategy.Visible, "Lowest usage fixes the strategy");
                    CaptainTarget lowest = selector.Build()!;
                    AssertEqual(CaptainTargetKindEnum.Runtime, lowest.Kind);
                    AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, lowest.Strategy);

                    selector.SetTarget(new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, Strict = false });
                    AssertEqual(CaptainTargetModeEnum.LowestUsage, selector.Mode.Value, "a lowest-usage target round-trips");
                    AssertFalse(selector.Strict.Value, "a saved Strict=false is kept");
                    selector.SetTarget(null);
                    AssertNull(selector.Build(), "SetTarget(null) returns to Default routing");
                    selector.Dispose();
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "target_preview_line", "The preview line posts the target and shows who would run it, the login and the remaining percent, or the wait reason", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/runtime-logins", StubHttpHandler.PageJson("[" + ArmadaJson.Serialize(Login()) + "]"));
                CaptainSelectionPreview preview = new CaptainSelectionPreview { Mode = UsageSelectionModeEnum.Enforce, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance,
                    ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom, EvaluatedUtc = DateTime.UtcNow, ActualCaptainId = "cpt_alpha", RunnerUpCaptainId = "cpt_beta",
                    SelectedLoginId = "rlg_found", SelectedAvailablePercent = 62, SelectedBand = UsageSelectionBandEnum.Comfortable, Candidates = Candidates() };
                stub.Json("POST", "/api/v1/captain-selection/preview", ArmadaJson.Serialize(preview));
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions", stub))
                {
                    CaptainTargetSelector selector = new CaptainTargetSelector(host.Tui.Context);
                    selector.PreviewDelayMilliseconds = 0;
                    selector.VesselId = () => "vsl_demo";
                    selector.Persona = () => "Worker";
                    selector.LoadLogins();
                    AssertTrue(host.PumpUntil(() => selector.Logins.Count == 1), "logins loaded");
                    AssertFalse(selector.PreviewLine.Visible, "no preview line for Default routing");
                    selector.SelectMode(CaptainTargetModeEnum.LowestUsage);
                    AssertTrue(selector.PreviewLine.Visible, "preview line shown for a target");
                    AssertTrue(host.PumpUntil(() => selector.PreviewCount == 1), "preview ran");
                    string line = selector.PreviewLine.Text;
                    TuiCase.Contains(line, "Will run on: Alpha captain", "chosen captain");
                    TuiCase.Contains(line, "foundation - foundation@example.org", "chosen login and account");
                    TuiCase.Contains(line, "62% left", "remaining percent");
                    TuiCase.Contains(line, "Runner-up: Beta captain", "runner-up");
                    CaptainTargetPreviewRequest sent = stub.LastBody<CaptainTargetPreviewRequest>("POST", "/api/v1/captain-selection/preview");
                    AssertEqual(CaptainTargetKindEnum.Runtime, sent.Target!.Kind, "runtime target");
                    AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, sent.Target.Strategy, "lowest usage");
                    AssertTrue(sent.Target.Strict, "strict by default");
                    AssertEqual("vsl_demo", sent.VesselId, "vessel");
                    AssertEqual("Worker", sent.Persona, "persona");

                    CaptainSelectionPreview waiting = new CaptainSelectionPreview { ReasonCode = UsageSelectionReasonCodes.LoginSignedOut, EvaluatedUtc = DateTime.UtcNow };
                    stub.Json("POST", "/api/v1/captain-selection/preview", ArmadaJson.Serialize(waiting));
                    selector.SelectMode(CaptainTargetModeEnum.Runtime);
                    AssertTrue(host.PumpUntil(() => selector.PreviewCount == 2), "second preview ran");
                    TuiCase.Contains(selector.PreviewLine.Text, "Would wait: The captain's runtime login is signed out", "wait reason with the fix");
                    selector.Dispose();
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "dispatch_sends_target", "Dispatch sends the chosen captain target on the voyage; the selector fits at 80x24", () =>
            {
                StubHttpHandler stub = TuiOpsPlanningSuite.Stub();
                stub.Json("POST", "/api/v1/voyages", "{\"Id\":\"vyg_9\",\"Title\":\"Fix it\"}");
                stub.Json("GET", "/api/v1/runtime-logins", StubHttpHandler.PageJson("[" + ArmadaJson.Serialize(Login()) + "]"));
                stub.Json("POST", "/api/v1/captain-selection/preview", ArmadaJson.Serialize(new CaptainSelectionPreview { ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom, ActualCaptainId = "cpt_1", EvaluatedUtc = DateTime.UtcNow }));
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/dispatch", stub))
                {
                    AssertTrue(host.WaitForText("Describe the work you want Armada to dispatch"), "dispatch\n" + host.Screen());
                    DispatchScreen screen = (DispatchScreen)((Armada.Tui.Screens.HubScreen)host.Tui.Shell.Screen!).Content;
                    AssertTrue(host.PumpUntil(() => screen.Vessel.Options.Count > 0 && screen.Target.Logins.Count == 1 && screen.Target.Captains.Count == 2), "choices loaded");
                    screen.Description.Text = "Fix it";
                    screen.Vessel.Choose(screen.Vessel.Options.First(o => o.Value == "vsl_demo"));
                    screen.Target.SelectMode(CaptainTargetModeEnum.Login);
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Select a login for the target"), "a login is required\n" + host.Screen());
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/voyages"), "nothing sent without a login");
                    screen.Target.Login.Choose(screen.Target.Login.Options.First(o => o.Value == "rlg_found"));
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/voyages") == 1), "voyage created");
                    Armada.Client.Models.VoyageCreateRequest voyage = stub.Last("POST", "/api/v1/voyages").BodyAs<Armada.Client.Models.VoyageCreateRequest>();
                    AssertEqual(CaptainTargetKindEnum.Login, voyage.CaptainTarget?.Kind, "login target");
                    AssertEqual("rlg_found", voyage.CaptainTarget?.LoginId, "login id");
                    AssertTrue(voyage.CaptainTarget!.Strict, "strict by default for a login");
                }

                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/dispatch", stub))
                {
                    AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is Armada.Tui.Screens.HubScreen h && h.Content is DispatchScreen), "dispatch at 80x24");
                    DispatchScreen screen = (DispatchScreen)((Armada.Tui.Screens.HubScreen)host.Tui.Shell.Screen!).Content;
                    screen.Target.SelectMode(CaptainTargetModeEnum.LowestUsage);
                    screen.Form.Scope.Focus(screen.Target.Runtime);
                    host.Pump();
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Lowest usage of runtime", "mode visible at 80x24");
                    TuiCase.Contains(frame, "Claude Code", "runtime visible at 80x24 by its display name");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "voyage_create_sends_target", "Create Voyage sends This captain as a non-strict captain target", () =>
            {
                StubHttpHandler stub = TuiOpsPlanningSuite.Stub();
                stub.Json("POST", "/api/v1/voyages", "{\"Id\":\"vyg_new\",\"Title\":\"Docs\"}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/voyages/create", stub))
                {
                    AssertTrue(host.WaitForText("Voyage Details"), "form\n" + host.Screen());
                    VoyageCreateScreen screen = (VoyageCreateScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Vessel.Options.Count > 0 && screen.Target.Captains.Count == 2), "choices loaded");
                    screen.VoyageTitle.Value = "Docs";
                    screen.Vessel.Choose(screen.Vessel.Options[0]);
                    screen.MissionTitles[0].Value = "Update README";
                    screen.Target.SelectMode(CaptainTargetModeEnum.Captain);
                    screen.Target.Captain.Choose(screen.Target.Captain.Options.First(o => o.Value == "cpt_1"));
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/voyages") == 1), "voyage created");
                    Armada.Client.Models.VoyageCreateRequest voyage = stub.Last("POST", "/api/v1/voyages").BodyAs<Armada.Client.Models.VoyageCreateRequest>();
                    AssertEqual(CaptainTargetKindEnum.Captain, voyage.CaptainTarget?.Kind, "captain target");
                    AssertEqual("cpt_1", voyage.CaptainTarget?.CaptainId, "captain id");
                    AssertFalse(voyage.CaptainTarget!.Strict, "This captain is not strict unless chosen");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "ask_dispatch_target_argument", "The Ask dispatch arguments carry captainTarget only when a target is chosen", () =>
            {
                AskDispatchDraft draft = new AskDispatchDraft();
                draft.VesselId = "vsl_a";
                draft.Missions = new List<AskDispatchMissionDraft> { new AskDispatchMissionDraft("One", "Do one") };
                AssertFalse(AskQuickActions.BuildDispatchArguments(draft).ContainsKey("captainTarget"), "no target by default");
                draft.CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, Strict = true };
                string json = AskQuickActions.BuildDispatchArguments(draft).ToJsonString();
                TuiCase.Contains(json, "\"captainTarget\":{\"kind\":\"Runtime\",\"runtime\":\"ClaudeCode\",\"strategy\":\"MostRemainingAllowance\",\"strict\":true}", "MCP captainTarget shape");
            }));

            cases.Add(TuiCase.Sync(Suite, "tab_shows_target_login_and_strategy", "The selection tab shows the target and its source, the effective strategy and its source, and the chosen login with band and percent", () =>
            {
                StubHttpHandler stub = Stub(canManage: false);
                CaptainSelectionDecisionView current = Decision("csd_current", "Alpha captain", CaptainSelectionOutcomes.Admitted);
                current.Target = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.ClaudeCode, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, Strict = true };
                current.TargetSource = CaptainTargetSourceEnum.Voyage;
                current.EffectiveStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance;
                current.StrategySource = CaptainTargetSourceEnum.Persona;
                current.SelectedLoginId = "rlg_found";
                current.SelectedBand = UsageSelectionBandEnum.Comfortable;
                current.SelectedAvailablePercent = 62;
                CaptainSelectionSummary summary = new CaptainSelectionSummary { MissionId = MissionId, CurrentMode = UsageSelectionModeEnum.Enforce,
                    CurrentStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, HistoryAvailable = true, CurrentAttempt = current, LatestDecision = current };
                stub.Json("GET", Base, ArmadaJson.Serialize(summary));
                CaptainSelectionDecisionDetail detail = Detail(current);
                detail.OmittedCandidates = new List<CaptainSelectionOmittedReason> { new CaptainSelectionOmittedReason { ReasonCode = UsageSelectionReasonCodes.LoginCooldown, Count = 2 } };
                stub.Json("GET", "/api/v1/captain-selection-decisions/csd_current", ArmadaJson.Serialize(detail));
                stub.Json("GET", "/api/v1/runtime-logins/rlg_found", ArmadaJson.Serialize(Login()));
                using (TuiTestHost host = TuiCase.SignedIn(180, 60, "/missions/" + MissionId, stub))
                {
                    MissionScreen screen = OpenSelection(host);
                    AssertTrue(host.PumpUntil(() => screen.Selection.Login != null), "login loaded");
                    AssertTrue(host.WaitForText("foundation@example.org"), "login account\n" + host.Screen());
                    string frame = host.Screen();
                    TuiUxCaptureSuite.Save(host, "mission-selection-panel-180x60");
                    TuiCase.Contains(frame, "Lowest usage Claude Code, strict  (Voyage assignment)", "target and source");
                    TuiCase.Contains(frame, "from Persona", "strategy source");
                    TuiCase.Contains(frame, "foundation (foundation@example.org)", "login name and account");
                    TuiCase.Contains(frame, "62% left", "remaining percent");
                    TuiCase.Contains(frame, "Comfortable", "band");
                    TuiCase.Contains(frame, "cooling down after a provider usage limit", "login reason text");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "login_reasons_are_readable", "The 1.6.0 login reasons read as actions instead of the generic routing text", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions", TuiFixtures.SignedInServer()))
                {
                    foreach (string code in new[] { UsageSelectionReasonCodes.LoginSignedOut, UsageSelectionReasonCodes.LoginConcurrencyLimit, UsageSelectionReasonCodes.LoginCooldown,
                        UsageSelectionReasonCodes.LoginMismatch, CaptainTargetText.HarborLacksRuntimeLogins, UsageSelectionReasonCodes.LoginInactive,
                        UsageSelectionReasonCodes.TieBreak, UsageSelectionReasonCodes.MoreApiKeySpend })
                    {
                        string text = CaptainTargetText.Reason(host.Tui.Context.Loc, code);
                        AssertNotNull(CaptainTargetText.LoginReason(code), code + " has text");
                        AssertEqual(CaptainTargetText.LoginReason(code), text, code);
                    }

                    AssertNull(CaptainTargetText.LoginReason(UsageSelectionReasonCodes.BelowReserve), "other codes use the shared catalog");
                }
            }));

            return new TestSuiteDescriptor(Suite, "TUI captain selection", cases);
        }

        private static RuntimeLogin Login()
            => new RuntimeLogin { Id = "rlg_found", Name = "foundation", Runtime = AgentRuntimeEnum.ClaudeCode, AccountEmail = "foundation@example.org", Status = RuntimeLoginStatusEnum.SignedIn };

        private static StubHttpHandler Stub(bool canManage)
        {
            StubHttpHandler stub = TuiFixtures.SignedInServer();
            stub.Json("GET", "/api/v1/missions/" + MissionId, "{\"Id\":\"" + MissionId + "\",\"Title\":\"Selection fixture\",\"Status\":\"Pending\",\"Priority\":100,"
                + "\"CreatedUtc\":\"2026-11-03T11:00:00Z\",\"LastUpdateUtc\":\"2026-11-03T12:00:00Z\"}");
            CaptainSelectionDecisionView current = Decision("csd_current", "Alpha captain", CaptainSelectionOutcomes.Admitted);
            CaptainSelectionSummary summary = new CaptainSelectionSummary
            {
                MissionId = MissionId, CurrentMode = UsageSelectionModeEnum.Enforce, CurrentStrategy = CaptainSelectionStrategyEnum.MostRemainingAllowance,
                HistoryAvailable = true, CurrentAttempt = current, LatestDecision = current, CanManageRecovery = canManage,
                Recovery = new UsageSelectionRecovery { Id = "ura_1", MissionId = MissionId, ActorUserId = "usr_admin", Reason = "Earlier approval",
                    AllowFallback = true, ReserveException = false, Revision = 3, CreatedUtc = DateTime.Parse("2026-11-03T12:30:00Z").ToUniversalTime() }
            };
            stub.Json("GET", Base, ArmadaJson.Serialize(summary));
            stub.Json("GET", "/api/v1/captain-selection-decisions/csd_current", ArmadaJson.Serialize(Detail(current)));
            CaptainSelectionDecisionView old = Decision("csd_old", "Historical captain", CaptainSelectionOutcomes.Waiting);
            stub.Json("GET", "/api/v1/captain-selection-decisions/csd_old", ArmadaJson.Serialize(Detail(old)));
            EnumerationResult<CaptainSelectionDecisionView> history = EnumerationResult<CaptainSelectionDecisionView>.Create(
                new EnumerationQuery { PageNumber = 1, PageSize = 10 }, new List<CaptainSelectionDecisionView> { current, old }, 2);
            stub.Json("GET", Base + "/history", ArmadaJson.Serialize(history));
            CaptainSelectionPreview preview = new CaptainSelectionPreview { MissionId = MissionId, Mode = UsageSelectionModeEnum.Enforce,
                Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance, ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom,
                EvaluatedUtc = DateTime.UtcNow, ActualCaptainId = "cpt_alpha", HypotheticalCaptainId = "cpt_alpha", Candidates = Candidates() };
            stub.Json("POST", Base + "/preview", ArmadaJson.Serialize(preview));
            return stub;
        }

        private static CaptainSelectionDecisionView Decision(string id, string captainName, string outcome)
            => new CaptainSelectionDecisionView
            {
                Id = id, TenantId = "default", MissionId = MissionId, Trigger = "Dispatch", Outcome = outcome,
                Mode = UsageSelectionModeEnum.Enforce, Strategy = CaptainSelectionStrategyEnum.MostRemainingAllowance,
                SelectedCaptainId = outcome == CaptainSelectionOutcomes.Admitted ? "cpt_alpha" : null,
                SelectedCaptainName = outcome == CaptainSelectionOutcomes.Admitted ? captainName : null,
                SelectedCaptainAvailable = true, IntendedModel = "opus-4", ReasonCode = UsageSelectionReasonCodes.SelectedForHeadroom,
                AlgorithmVersion = "usage-bands-v2", PolicyRevisionId = "csp_1", EvaluatedUtc = DateTime.Parse("2026-11-03T12:00:00Z").ToUniversalTime()
            };

        private static CaptainSelectionDecisionDetail Detail(CaptainSelectionDecisionView decision)
            => new CaptainSelectionDecisionDetail { Decision = decision, Policy = new Armada.Core.Settings.UsageSelectionSettings(), Candidates = Candidates(),
                OmittedCandidates = new List<CaptainSelectionOmittedReason> { new CaptainSelectionOmittedReason { ReasonCode = UsageSelectionReasonCodes.UsageStale, Count = 812 } } };

        private static EnumerationResult<CaptainSelectionCandidateView> Candidates()
            => EnumerationResult<CaptainSelectionCandidateView>.Create(new EnumerationQuery { PageNumber = 1, PageSize = 10 }, new List<CaptainSelectionCandidateView>
            {
                new CaptainSelectionCandidateView { CaptainId = "cpt_alpha", CaptainName = "Alpha captain", Model = "opus", Rank = 1, CanSelect = true, CaptainAvailable = true,
                    Band = UsageSelectionBandEnum.Comfortable, ReasonCode = UsageSelectionReasonCodes.SufficientHeadroom, AvailablePercent = 58, ActualSelection = true, HypotheticalSelection = true },
                new CaptainSelectionCandidateView { CaptainId = "cpt_beta", CaptainName = "Beta captain", Model = "sonnet", Rank = 2, CanSelect = false, CaptainAvailable = true,
                    Band = UsageSelectionBandEnum.Blocked, ReasonCode = UsageSelectionReasonCodes.BelowReserve, AvailablePercent = 9 }
            }, 2);

        private static MissionScreen OpenSelection(TuiTestHost host)
        {
            AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is MissionScreen m && m.Mission != null), "mission loaded\n" + host.Screen());
            MissionScreen screen = (MissionScreen)host.Tui.Shell.Screen!;
            for (int i = 0; i < 8 && !ReferenceEquals(screen.CurrentPanel, screen.Selection); i++) host.Press("]");
            AssertTrue(ReferenceEquals(screen.CurrentPanel, screen.Selection), "selection tab selected");
            AssertTrue(host.PumpUntil(() => screen.Selection.Loaded), "selection panel loaded\n" + host.Screen());
            host.Screen();
            return screen;
        }

        private static string Status(TuiTestHost host)
        {
            string[] lines = host.Screen().Split('\n');
            return lines[host.Height - 1];
        }
    }
}
