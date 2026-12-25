namespace Test.Shared.Suites.Tui.ActivitySystem
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui.Bodies;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Headless keyboard flows for the setup wizard against a stubbed server: every step with its POST body,
    /// validation, Back, Skip Setup, existing-record reuse, dispatch warnings, and the auto-open rule.
    /// </summary>
    public sealed class TuiSetupWizardSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.System.Setup";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "walk_all_steps", "Keyboard walk creates fleet, vessel and captain, asks the executive, and shows its answer", () =>
            {
                StubHttpHandler stub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "resources loaded");
                    string frame = host.Screen();
                    TuiScreenDump.Write("setup-objective", frame);
                    TuiCase.Contains(frame, "Set Up Armada", "title");
                    TuiCase.Contains(frame, "Step 1 of 5", "step count");
                    TuiCase.Contains(frame, "Name a group", "what the wizard does");

                    host.Press("enter");
                    AssertEqual(1, screen.Current, "fleet step");
                    AssertEqual(SetupWizardModeEnum.New, screen.FleetMode, "new fleet on empty server");
                    TuiScreenDump.Write("setup-fleet", host.Screen());

                    host.Press("ctrl+u").Type("Lab Fleet").Press("tab").Press("ctrl+u").Type("Setup lab");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 2), "advanced to vessel");
                    AssertEqual(1, stub.CountFor("POST", "/api/v1/fleets"), "one fleet post");
                    SetupWizardFleetBody fleetBody = stub.LastBody<SetupWizardFleetBody>("POST", "/api/v1/fleets");
                    AssertEqual("Lab Fleet", fleetBody.Name, "fleet name");
                    AssertEqual("Setup lab", fleetBody.Description, "fleet description");
                    TuiCase.Contains(host.Screen(), "Created fleet \"Lab Fleet\".", "fleet result");
                    AssertEqual("flt_new", screen.ActiveFleetId, "active fleet");

                    host.Type("armada").Press("tab").Press("tab").Type("/tmp/repo");
                    TuiScreenDump.Write("setup-vessel", host.Screen());
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 3), "advanced to captain");
                    AssertEqual(1, stub.CountFor("POST", "/api/v1/vessels"), "one vessel post");
                    SetupWizardVesselBody vesselBody = stub.LastBody<SetupWizardVesselBody>("POST", "/api/v1/vessels");
                    AssertEqual("armada", vesselBody.Name, "vessel name");
                    AssertEqual("/tmp/repo", vesselBody.RepoUrl, "repo url");
                    AssertEqual("flt_new", vesselBody.FleetId, "fleet id");
                    AssertEqual("main", vesselBody.DefaultBranch, "default branch");
                    AssertEqual("None", vesselBody.LandingMode, "landing mode");
                    AssertEqual(true, vesselBody.EnableModelContext, "model context toggle");
                    AssertEqual(1, vesselBody.MaxParallelVoyages, "voyage limit");
                    AssertEqual(4, vesselBody.MaxParallelMissionsPerVoyage, "mission limit");

                    TuiScreenDump.Write("setup-captain", host.Screen());
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 4), "advanced to the question");
                    AssertEqual(1, stub.CountFor("POST", "/api/v1/captains"), "one captain post");
                    StubRequest captainPost = stub.Last("POST", "/api/v1/captains");
                    SetupWizardCaptainBody captainBody = captainPost.BodyAs<SetupWizardCaptainBody>();
                    AssertEqual("Setup Captain", captainBody.Name, "captain name");
                    AssertEqual("ClaudeCode", captainBody.Runtime, "captain runtime");
                    AssertEqual("Standard", captainBody.Tier, "captain tier");
                    AssertNull(captainBody.SystemInstructions, "no instructions of the wizard's own");
                    AssertFalse(JsonShape.HasPropertyAnywhere(captainPost.Body, "RuntimeOptionsJson"), "no mux options: " + captainPost.Body);

                    TuiScreenDump.Write("setup-question", host.Screen());
                    AssertTrue(host.WaitForText("Ada is your executive"), "the executive's name\n" + host.Screen());
                    TuiCase.Contains(screen.Question.Value, "armada (/tmp/repo)", "the question names the vessel");
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Ada is reading the repository"), "waiting\n" + host.Screen());
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/conversations") == 1), "conversation opened");
                    ConversationCreateRequest conversation = stub.LastBody<ConversationCreateRequest>("POST", "/api/v1/conversations");
                    AssertEqual("vsl_new cpt_new", conversation.VesselId + " " + conversation.CaptainId, "about the vessel, with the captain");
                    AssertTrue(host.WaitForText("It is an orchestrator."), "the answer\n" + host.Screen());
                    AssertEqual(SetupFirstAnswerStateEnum.Answered, screen.Answer.State, "answered");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/missions"), "no mission is sent");
                    TuiScreenDump.Write("setup-answer", host.Screen());

                    SetupWizardPanel panel = screen.Panels[4];
                    for (int i = 0; i < 4 && !ReferenceEquals(panel.Scope.Focused, panel.Actions); i++) host.Press("tab");
                    AssertTrue(Focused(panel.Actions, "Keep Talking"), "the first action");
                    host.Press("enter");
                    AssertTrue(host.Tui.Context.Prefs.Current.SetupCompleted, "completed flag");
                    AssertEqual("/conversations/cnv_1", host.Tui.Context.Router.Current!.Path, "the conversation");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "no_repository", "An organization without a repository can finish setup: No Repository Yet skips the vessel, and the executive is asked without one", () =>
            {
                StubHttpHandler stub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    host.Press("ctrl+s");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 2), "vessel step");
                    string frame = host.Screen();
                    TuiScreenDump.Write("setup-no-repository", frame);
                    TuiCase.Contains(frame, "No Repository Yet", "the way on is in view at 80x24\n" + frame);
                    screen.Panels[2].Actions.Buttons.First(b => b.Label == "No Repository Yet").Press();
                    AssertTrue(host.PumpUntil(() => screen.Current == 3), "went on to the captain");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/vessels"), "no vessel registered");
                    TuiCase.Contains(host.Screen(), "No repository yet", "the captain step says so\n" + host.Screen());
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 4), "the question");
                    TuiCase.Contains(screen.Question.Value, "no repository", "a question that does not need a repository");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/conversations") == 1), "conversation opened");
                    ConversationCreateRequest conversation = stub.LastBody<ConversationCreateRequest>("POST", "/api/v1/conversations");
                    AssertNull(conversation.VesselId, "about no vessel");
                    AssertEqual("cpt_new", conversation.CaptainId, "with the captain");
                    AssertTrue(host.PumpUntil(() => screen.Answer.State == SetupFirstAnswerStateEnum.Answered), "answered");
                    TuiScreenDump.Write("setup-no-repository-answer", host.Screen());
                    List<string> labels = screen.Panels[4].Actions.Buttons.Select(b => b.Label).ToList();
                    AssertFalse(labels.Contains("Prepare Repository"), "no repository to prepare: " + String.Join("|", labels));
                    screen.Panels[4].Actions.Buttons.First(b => b.Label == "Finish").Press();
                    AssertTrue(host.Tui.Context.Prefs.Current.SetupCompleted, "setup is done and does not open again");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "no_repository_german", "In German at 80x24 No Repository Yet is in view and the question needs no repository", () =>
            {
                StubHttpHandler stub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/setup", stub))
                {
                    TuiPlanningFixtures.InGerman(host);
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    host.Press("ctrl+s");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 2), "vessel step");
                    string frame = host.Screen();
                    ActivitySystem.TuiScreenDump.Write("setup-no-repository-de", frame);
                    TuiCase.Contains(frame, "[ Noch kein Repository ]", "the button, whole, in German\n" + frame);
                    screen.SkipRepository();
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 4), "the question");
                    frame = host.Screen();
                    ActivitySystem.TuiScreenDump.Write("setup-no-repository-question-de", frame);
                    TuiCase.Contains(frame, "[ Fragen ]", "the way to ask is in view\n" + frame);
                    TuiCase.Contains(screen.Question.Value, "Ich habe noch kein Repository", "the question in German");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "small_terminal", "In 80x24 the keys shown start the setup, a form keeps its fields in view, and a missing value takes the cursor", () =>
            {
                StubHttpHandler stub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    host.Press("ctrl+s");
                    AssertEqual(1, screen.Current, "Ctrl+S starts");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 2), "vessel step");
                    string frame = host.Screen();
                    foreach (string label in new string[] { "Name", "Repository URL", "Default Branch" }) TuiCase.Contains(frame, label, label + " is in view\n" + frame);
                    host.Type("svc").Press("ctrl+s");
                    AssertTrue(host.WaitForText("Repository URL is required."), "why\n" + host.Screen());
                    host.Type("/tmp/svc").Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 3), "typing went to the missing field\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "answer_fails", "An answer that fails says why, can be asked again in the same conversation, and leads back to the captains", () =>
            {
                StubHttpHandler stub = PopulatedServer();
                stub.Json("POST", "/api/v1/conversations/cnv_1/messages/enumerate", Messages("Error", "The agent is not signed in."));
                using (TuiTestHost host = TuiCase.SignedIn(80, 30, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    screen.SubmitFleet();
                    screen.SubmitVessel();
                    screen.SubmitCaptain();
                    AssertEqual(4, screen.Current, "question");
                    screen.SubmitQuestion();
                    AssertTrue(host.PumpUntil(() => screen.Answer.State == SetupFirstAnswerStateEnum.Failed), "failed");
                    TuiCase.Contains(host.Screen(), "The agent is not signed in.", "why, in a narrow window");
                    SetupWizardActionBar actions = screen.Panels[4].Actions;
                    AssertEqual("Try Again|Choose Another Captain|Open Conversation", String.Join("|", actions.Buttons.Select(b => b.Label)), "ways on");
                    actions.Buttons[0].Press();
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/conversations/cnv_1/messages") == 2), "asked again");
                    AssertEqual(1, stub.CountFor("POST", "/api/v1/conversations"), "in the same conversation");
                    AssertTrue(host.PumpUntil(() => screen.Answer.State == SetupFirstAnswerStateEnum.Failed), "failed again");
                    actions.Buttons.First(b => b.Label == "Choose Another Captain").Press();
                    AssertEqual(3, screen.Current, "captains");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "captain_cannot_host", "A captain that cannot host an executive is explained where it is picked, and the dashboard names the same runtimes", () =>
            {
                StubHttpHandler stub = PopulatedServer();
                stub.Json("GET", "/api/v1/captains", "{\"Objects\":[{\"Id\":\"cpt_anti\",\"Name\":\"Robot\",\"Runtime\":\"Antigravity\",\"State\":\"Idle\"}],\"TotalRecords\":1}");
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    AssertEqual(SetupWizardModeEnum.New, screen.CaptainMode, "offers a new captain first");
                    screen.GoTo(3);
                    screen.SetCaptainMode(SetupWizardModeEnum.Existing);
                    TuiCase.Contains(host.Screen(), "Missions only", "marked in the list");
                    screen.SubmitCaptain();
                    AssertTrue(host.WaitForText("Robot runs on Antigravity"), "why\n" + host.Screen());
                    AssertEqual(3, screen.Current, "stays on the step");
                }

                string shared = System.IO.File.ReadAllText(System.IO.Path.Combine(DashboardSource.RepoRoot(), "src/Armada.Dashboard/src/lib/firstAnswer.ts"));
                foreach (AgentRuntimeEnum runtime in Enum.GetValues<AgentRuntimeEnum>())
                    AssertEqual(Armada.Core.Services.CaptainThreadMcpPlanner.SupportsApprovalGating(runtime), shared.Contains("'" + runtime + "'", StringComparison.Ordinal), "EXECUTIVE_RUNTIMES and " + runtime);
            }));

            cases.Add(TuiCase.Sync(Suite, "what_changed", "The first sign-in after an upgrade opens What Changed and marks it seen; a server that was never upgraded has no such tab", () =>
            {
                StubHttpHandler stub = PopulatedServer();
                stub.Json("GET", "/api/v1/upgrade-report", "{\"Report\":{\"Id\":\"upg_1\",\"Status\":\"Completed\",\"ToProductVersion\":\"2.0.0\",\"CompletedUtc\":\"2026-12-01T00:00:00Z\",\"Detail\":{\"Findings\":[{\"Kind\":\"NameNotResolved\",\"Severity\":\"Warning\",\"Subject\":\"Old name\",\"Message\":\"has no employee\"}]}},\"Show\":true,\"Harbors\":[{\"Id\":\"hbr_1\",\"Name\":\"Laptop\"}]}");
                stub.Json("POST", "/api/v1/upgrade-report/seen", "{\"Show\":false}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 60, "/missions", stub))
                {
                    _ = SetupWizardAutoOpen.CheckAsync(host.Tui.Context);
                    AssertTrue(host.WaitForText("armada login"), "opened\n" + host.Screen());
                    string frame = host.Screen();
                    TuiScreenDump.Write("what-changed", frame);
                    foreach (string text in new string[] { "What Changed", "Harbors to update", "Laptop", "Please check", "Old name" }) TuiCase.Contains(frame, text, text);
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/upgrade-report/seen") == 1), "marked seen");
                }

                stub = PopulatedServer();
                stub.Json("GET", "/api/v1/upgrade-report", "{\"Report\":null,\"Show\":false,\"Harbors\":[]}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/server?tab=diagnostics", stub))
                {
                    System.Threading.Tasks.Task check = SetupWizardAutoOpen.CheckAsync(host.Tui.Context);
                    AssertTrue(host.PumpUntil(() => check.IsCompleted), "checked");
                    host.Pump();
                    AssertFalse(host.Screen().Contains("What Changed", StringComparison.Ordinal), "no tab\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "what_changed_pages", "What Changed says where the sign-in code is, and scrolls a page with PgDn and to its end with End, also from its header", () =>
            {
                StubHttpHandler stub = PopulatedServer();
                // The finding the upgrade writes when it disables the default password, as the server sends it, first.
                string retired = System.Text.Json.JsonSerializer.Serialize(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredentialRetired, UpgradeFindingSeverityEnum.Warning, Armada.Core.Constants.DefaultUserEmail,
                    new Armada.Core.Services.Localization.ServerMessage(Armada.Core.Services.Localization.UpgradeMessages.DefaultPasswordRetired), 1));
                string findings = retired + "," + String.Join(",", Enumerable.Range(1, 40).Select(n => "{\"Kind\":\"NameNotResolved\",\"Severity\":\"Warning\",\"Subject\":\"Name " + n + "\",\"Message\":\"has no employee\"}"));
                stub.Json("GET", "/api/v1/upgrade-report", "{\"Report\":{\"Id\":\"upg_1\",\"Status\":\"Completed\",\"ToProductVersion\":\"2.0.0\",\"CompletedUtc\":\"2026-12-01T00:00:00Z\",\"Detail\":{\"Findings\":[" + findings + "]}},\"Show\":true,\"Harbors\":[]}");
                stub.Json("POST", "/api/v1/upgrade-report/seen", "{\"Show\":false}");
                using (TuiTestHost host = TuiCase.SignedIn(100, 24, "/missions", stub))
                {
                    _ = SetupWizardAutoOpen.CheckAsync(host.Tui.Context);
                    AssertTrue(host.WaitForText("What moved"), "opened\n" + host.Screen());
                    WhatChangedScreen page = (WhatChangedScreen)((HubScreen)host.Tui.Shell.Screen!).Content;
                    TuiCase.Contains(page.Body.PlainText, "first-sign-in.txt", "Please check says where the code is");
                    TuiCase.Contains(page.Body.PlainText, "armada login --code", "and how to use it");
                    // From the header's buttons too (where Shift+Tab or a tab change leaves the focus), as in v2-sim4.
                    host.Press("shift+tab").Pump();
                    AssertFalse(page.Body.IsFocused, "the header has the focus");
                    host.Press("pgdn").Pump();
                    AssertFalse(host.Screen().Contains("What moved", StringComparison.Ordinal), "PgDn scrolled\n" + host.Screen());
                    host.Press("end").Pump();
                    AssertTrue(host.Screen().Contains("Name 40", StringComparison.Ordinal), "End shows the last line\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "validation_and_back", "Validation blocks the step with the dashboard message and Back keeps entered values", () =>
            {
                StubHttpHandler stub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    screen.GoTo(1);
                    host.Press("ctrl+u").Press("ctrl+s");
                    AssertTrue(host.WaitForText("Fleet name is required."), "fleet validation");
                    AssertFalse(screen.CanAdvance(), "next disabled without a fleet");
                    host.Type("Fleet A").Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 2), "vessel step");

                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Vessel name is required."), "vessel name validation");
                    host.Type("svc");
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Repository URL is required."), "repo validation");
                    screen.RepoUrl.Value = "/tmp/svc";
                    screen.LandingMode.SetValue("LocalMerge");
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Local Merge needs a working directory to merge into."), "local merge validation");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/vessels"), "no vessel post");

                    host.Press("tab");
                    AssertTrue(ReferenceEquals(screen.Scope.Focused, screen.Panels[2]) || ReferenceEquals(screen.Scope.Focused, screen.Navigation), "focus moves");
                    screen.Navigation.Buttons.First(b => b.Label == "Back").Press();
                    host.Pump();
                    AssertEqual(1, screen.Current, "back to fleet");
                    TuiCase.Contains(host.Screen(), "Use Fleet", "fleet step shows existing mode");
                    screen.Navigation.Buttons.First(b => b.Label == "Next").Press();
                    host.Pump();
                    AssertEqual(2, screen.Current, "forward again");
                    AssertEqual("svc", screen.VesselName.Value, "vessel name kept");
                    AssertEqual("/tmp/svc", screen.RepoUrl.Value, "repo kept");
                    TuiCase.Contains(host.Screen(), "svc", "value rendered");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "merge_and_push", "Merge and Push is offered after Local Merge and can publish without a working directory", () =>
            {
                StubHttpHandler stub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    AssertEqual("|None|LocalMerge|MergeAndPush|PullRequest|MergeQueue", String.Join("|", screen.LandingMode.Options.Select(o => o.Value)), "landing options");
                    AssertEqual("Merge and Push", screen.LandingMode.Options.First(o => o.Value == "MergeAndPush").Label, "short name");
                    screen.GoTo(1);
                    host.Press("ctrl+u").Type("Fleet A").Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 2), "vessel step");
                    screen.VesselName.Value = "svc";
                    screen.RepoUrl.Value = "/tmp/svc";
                    screen.LandingMode.Choose(screen.LandingMode.Options.First(o => o.Value == "LocalMerge"));
                    AssertTrue(host.WaitForText("Finished work is merged into the working directory. Nothing is pushed."), "LocalMerge hint says nothing is pushed\n" + host.Screen());
                    screen.LandingMode.Choose(screen.LandingMode.Options.First(o => o.Value == "MergeAndPush"));
                    AssertTrue(host.WaitForText("then pushed to the target"), "MergeAndPush hint\n" + host.Screen());
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 3), "advanced to captain");
                    AssertEqual(1, stub.CountFor("POST", "/api/v1/vessels"), "one vessel post");
                    SetupWizardVesselBody vesselBody = stub.LastBody<SetupWizardVesselBody>("POST", "/api/v1/vessels");
                    AssertEqual("MergeAndPush", vesselBody.LandingMode, "landing mode");
                    AssertNull(vesselBody.WorkingDirectory, "No mapped checkout is needed for isolated publication");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "skip_setup", "Skip Setup sets the completed preference and opens the Dashboard", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/setup", EmptyServer()))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertFalse(host.Tui.Context.Prefs.Current.SetupCompleted, "not completed");
                    for (int i = 0; i < 4 && !Focused(screen.Navigation, "Skip Setup"); i++) host.Press("tab");
                    AssertTrue(Focused(screen.Navigation, "Skip Setup"), "skip focused");
                    host.Press("enter");
                    AssertTrue(host.Tui.Context.Prefs.Current.SetupCompleted, "completed after skip");
                    AssertEqual("/", host.Tui.Context.Router.Current!.Path, "dashboard");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "existing_records", "Existing fleets, vessels, and idle captains are reused without creating records", () =>
            {
                StubHttpHandler stub = PopulatedServer();
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    AssertEqual(SetupWizardModeEnum.Existing, screen.FleetMode, "fleet existing");
                    AssertEqual(SetupWizardModeEnum.Existing, screen.VesselMode, "vessel existing");
                    AssertEqual(SetupWizardModeEnum.Existing, screen.CaptainMode, "captain existing");
                    AssertEqual(1, screen.IdleCaptains().Count, "only idle captains offered");
                    screen.GoTo(1);
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 2), "fleet reused");
                    TuiCase.Contains(host.Screen(), "Using fleet \"Main\".", "using fleet");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 3), "vessel reused");
                    AssertEqual("flt_main", screen.ActiveFleetId, "vessel fleet adopted");
                    TuiScreenDump.Write("setup-captain-existing", host.Screen());
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => screen.Current == 4), "captain reused");
                    AssertEqual("cpt_idle", screen.ActiveCaptainId, "idle captain");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/fleets") + stub.CountFor("POST", "/api/v1/vessels") + stub.CountFor("POST", "/api/v1/captains"), "nothing created");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "mux_captain", "A Mux captain requires an endpoint and sends the runtime options the dashboard builds", () =>
            {
                StubHttpHandler stub = EmptyServer();
                stub.Json("GET", "/api/v1/runtimes/mux/endpoints", "{\"Success\":true,\"MaxResults\":1000,\"TotalRecords\":1,\"Objects\":[{\"Name\":\"local\",\"AdapterType\":\"openai\",\"Model\":\"gpt\"}]}");
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    screen.GoTo(3);
                    screen.Runtime.Choose(screen.Runtime.Options.First(o => o.Value == AgentRuntimeEnum.Mux));
                    AssertTrue(host.WaitForText("1 saved Mux endpoint(s) available."), "endpoint hint");
                    screen.SubmitCaptain();
                    AssertTrue(host.WaitForText("Mux captains require a named Mux endpoint."), "mux validation");
                    screen.MuxEndpoint.Value = "local";
                    screen.MuxTemperature.Value = "0.5";
                    screen.MuxMaxTokens.Value = "2048x";
                    screen.SubmitCaptain();
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/captains") == 1), "captain posted");
                    SetupWizardCaptainBody body = stub.LastBody<SetupWizardCaptainBody>("POST", "/api/v1/captains");
                    AssertEqual("Mux", body.Runtime, "runtime");
                    AssertNotNull(body.RuntimeOptionsJson, "runtime options sent");
                    AssertEqual("local", JsonHelper.Deserialize<SetupWizardMuxOptionsBody>(body.RuntimeOptionsJson!).Endpoint, "runtime options endpoint: " + body.RuntimeOptionsJson);
                    string json = SetupWizardScreen.BuildMuxRuntimeOptionsJson(AgentRuntimeEnum.Mux, "local", "", "", "0.5", "2048x", "", "deny")!;
                    SetupWizardMuxOptionsBody options = JsonHelper.Deserialize<SetupWizardMuxOptionsBody>(json);
                    AssertEqual(1, options.SchemaVersion, "schema version: " + json);
                    AssertEqual(0.5, options.Temperature, "temperature: " + json);
                    AssertEqual(2048, options.MaxTokens, "max tokens: " + json);
                    AssertEqual("deny", options.ApprovalPolicy, "approval policy: " + json);
                    AssertNull(SetupWizardScreen.BuildMuxRuntimeOptionsJson(AgentRuntimeEnum.ClaudeCode, "x", "", "", "", "", "", ""), "not mux");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "api_endpoint_captain", "An API endpoint captain asks for an inference endpoint, takes the only one, and can be created", () =>
            {
                StubHttpHandler stub = EmptyServer();
                stub.Json("POST", "/api/v1/model-endpoints/enumerate", "{\"Success\":true,\"MaxResults\":1000,\"TotalRecords\":2,\"Objects\":[{\"Id\":\"mep_e\",\"Name\":\"vectors\",\"Kind\":\"Embedding\"},{\"Id\":\"mep_1\",\"Name\":\"local\",\"Kind\":\"Inference\",\"Model\":\"qwen\"}]}");
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    screen.GoTo(3);
                    screen.Runtime.Choose(screen.Runtime.Options.First(o => o.Value == AgentRuntimeEnum.ApiEndpoint));
                    AssertTrue(host.PumpUntil(() => screen.InferenceEndpoint.Value == "mep_1"), "the only inference endpoint is chosen");
                    screen.InferenceEndpoint.SetValue("");
                    screen.SubmitCaptain();
                    AssertTrue(host.WaitForText("API-endpoint captains require an inference endpoint."), "validation");
                    screen.InferenceEndpoint.SetValue("mep_1");
                    screen.SubmitCaptain();
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/captains") == 1), "captain posted");
                    SetupWizardCaptainBody body = stub.LastBody<SetupWizardCaptainBody>("POST", "/api/v1/captains");
                    AssertEqual("ApiEndpoint mep_1", body.Runtime + " " + body.ModelEndpointId, "runtime and endpoint");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "missions_at_once", "Missions At Once creates that many single-slot captains for a CLI runtime and one multi-slot captain for an endpoint runtime", () =>
            {
                StubHttpHandler stub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/setup", stub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    screen.GoTo(3);
                    AssertTrue(host.WaitForText("Missions At Once"), "field shown\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "CLI runtimes run one mission each", "rule hint");
                    screen.Parallelism.Value = "3";
                    screen.SubmitCaptain();
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/captains") == 3), "three captains posted");
                    List<string?> names = stub.RequestsFor("POST", "/api/v1/captains").Select(r => JsonHelper.Deserialize<SetupWizardCaptainBody>(r.Body).Name).ToList();
                    AssertEqual("Setup Captain,Setup Captain 2,Setup Captain 3", String.Join(",", names));
                    AssertTrue(stub.RequestsFor("POST", "/api/v1/captains").All(r => JsonHelper.Deserialize<SetupWizardCaptainBody>(r.Body).MaxConcurrency == 1), "single-slot CLI captains");
                    AssertTrue(host.WaitForText("Created 3 captains"), "summary\n" + host.Screen());
                }
                StubHttpHandler endpointStub = EmptyServer();
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/setup", endpointStub))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    screen.GoTo(3);
                    screen.Runtime.Choose(screen.Runtime.Options.First(o => o.Value == AgentRuntimeEnum.Mux));
                    screen.MuxEndpoint.Value = "local";
                    screen.Parallelism.Value = "40";
                    screen.SubmitCaptain();
                    AssertTrue(host.PumpUntil(() => endpointStub.CountFor("POST", "/api/v1/captains") == 1), "one captain posted");
                    AssertEqual(16, endpointStub.LastBody<SetupWizardCaptainBody>("POST", "/api/v1/captains").MaxConcurrency, "slots clamped to 16");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "question_guards", "A question needs a vessel and a captain", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/setup", EmptyServer()))
                {
                    SetupWizardScreen screen = Current(host);
                    AssertTrue(host.PumpUntil(() => !screen.Loading), "loaded");
                    screen.GoTo(4);
                    screen.SubmitQuestion();
                    AssertTrue(host.WaitForText("Choose a vessel and a captain first."), "guard");
                    AssertFalse(screen.CanAdvance(), "the last step");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "auto_open_rule", "The auto-open rule matches the dashboard", () =>
            {
                SetupWizardDecision empty = SetupWizardAutoOpen.Decide(false, false, false, true);
                AssertTrue(empty.Open && empty.ClearCompleted, "empty deployment opens and clears the flag");
                AssertTrue(SetupWizardAutoOpen.Decide(true, false, true, false).Open, "missing vessel opens");
                AssertFalse(SetupWizardAutoOpen.Decide(true, false, true, true).Open, "completed suppresses");
                AssertFalse(SetupWizardAutoOpen.Decide(true, true, true, false).Open, "complete deployment does not open");
                AssertTrue(SetupWizardAutoOpen.Decide(null, null, null, true).Open, "failed check opens");
                AssertFalse(SetupWizardAutoOpen.Decide(true, false, true, true).ClearCompleted, "flag kept");
            }));

            cases.Add(TuiCase.Sync(Suite, "auto_open_host", "After sign-in an empty server opens the wizard and a populated one does not", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions", EmptyServer()))
                {
                    host.Tui.Context.Prefs.Current.SetupCompleted = true;
                    SetupWizardAutoOpen.CheckAsync(host.Tui.Context);
                    AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is SetupWizardScreen), "wizard opened");
                    AssertFalse(host.Tui.Context.Prefs.Current.SetupCompleted, "stale flag cleared");
                    TuiCase.Contains(host.Screen(), "Set Up Armada", "wizard rendered");
                }

                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions", PopulatedServer()))
                {
                    System.Threading.Tasks.Task check = SetupWizardAutoOpen.CheckAsync(host.Tui.Context);
                    AssertTrue(host.PumpUntil(() => check.IsCompleted), "check finished");
                    host.Pump();
                    AssertFalse(host.Tui.Shell.Screen is SetupWizardScreen, "not opened");
                    AssertEqual("/missions", host.Tui.Context.Router.Current!.Path, "stays");
                }

                // A member of an organization sees none of its fleets or captains, which is no reason to set Armada up.
                StubHttpHandler member = EmptyServer();
                member.On("GET", "/api/v1/whoami", body => StubHttpHandler.Response(HttpStatusCode.OK, TuiFixtures.WhoAmI().Replace("\"IsAdmin\":true,\"IsTenantAdmin\":true", "\"IsAdmin\":false,\"IsTenantAdmin\":false")));
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/missions", member))
                {
                    AssertFalse(host.Tui.Context.Session.IsTenantAdmin, "signed in as a member");
                    System.Threading.Tasks.Task check = SetupWizardAutoOpen.CheckAsync(host.Tui.Context);
                    AssertTrue(host.PumpUntil(() => check.IsCompleted), "check finished");
                    host.Pump();
                    AssertFalse(host.Tui.Shell.Screen is SetupWizardScreen, "a member is not sent to the wizard");
                    AssertEqual("/missions", host.Tui.Context.Router.Current!.Path, "and stays");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI setup wizard", cases: cases);
        }

        private static StubHttpHandler EmptyServer()
        {
            StubHttpHandler stub = TuiFixtures.SignedInServer();
            string empty = "{\"Objects\":[],\"TotalRecords\":0}";
            stub.Json("GET", "/api/v1/fleets", empty);
            stub.Json("GET", "/api/v1/vessels", empty);
            stub.Json("GET", "/api/v1/captains", empty);
            stub.On("POST", "/api/v1/fleets", body => StubHttpHandler.Response(HttpStatusCode.Created, JsonHelper.Deserialize<SetupWizardFleetBody>(body).Name == "Fleet A" ? "{\"Id\":\"flt_new\",\"Name\":\"Fleet A\"}" : "{\"Id\":\"flt_new\",\"Name\":\"Lab Fleet\"}"));
            stub.Json("POST", "/api/v1/vessels", "{\"Id\":\"vsl_new\",\"Name\":\"armada\",\"FleetId\":\"flt_new\",\"RepoUrl\":\"/tmp/repo\",\"DefaultBranch\":\"main\"}");
            stub.Json("POST", "/api/v1/captains", "{\"Id\":\"cpt_new\",\"Name\":\"Setup Captain\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\"}");
            Executive(stub);
            return stub;
        }

        internal static StubHttpHandler PopulatedServer()
        {
            StubHttpHandler stub = TuiFixtures.SignedInServer();
            stub.Json("GET", "/api/v1/fleets", "{\"Objects\":[{\"Id\":\"flt_main\",\"Name\":\"Main\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/vessels", "{\"Objects\":[{\"Id\":\"vsl_main\",\"Name\":\"armada\",\"FleetId\":\"flt_main\",\"RepoUrl\":\"/tmp/a\",\"DefaultBranch\":\"main\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/captains", "{\"Objects\":[{\"Id\":\"cpt_busy\",\"Name\":\"Busy\",\"State\":\"Working\"},{\"Id\":\"cpt_idle\",\"Name\":\"Idle One\",\"State\":\"Idle\"}],\"TotalRecords\":2}");
            Executive(stub);
            return stub;
        }

        private static void Executive(StubHttpHandler stub)
        {
            SetupFirstAnswer.PollMs = 20;
            stub.Json("POST", "/api/v1/employees/enumerate", "{\"Objects\":[{\"Id\":\"emp_1\",\"Name\":\"Ada\",\"IsBuiltIn\":true}],\"TotalRecords\":1}");
            stub.Json("POST", "/api/v1/conversations", "{\"Id\":\"cnv_1\"}", HttpStatusCode.Created);
            stub.Json("POST", "/api/v1/conversations/cnv_1/messages", "{\"MessageId\":\"cmsg_1\",\"TurnId\":\"turn_1\"}", HttpStatusCode.Accepted);
            stub.Json("GET", "/api/v1/conversations/cnv_1", "{\"Conversation\":{\"Id\":\"cnv_1\"}}");
            int polls = 0;
            stub.On("POST", "/api/v1/conversations/cnv_1/messages/enumerate", body => StubHttpHandler.Response(HttpStatusCode.OK, ++polls < 5 ? "{\"Messages\":[],\"HasMore\":false}" : Messages("Text", "It is an orchestrator.")));
        }

        private static string Messages(string kind, string text)
        {
            return "{\"Messages\":[{\"Id\":\"cmsg_1\",\"Sequence\":1,\"Role\":\"User\",\"Kind\":\"Text\",\"ContentText\":\"q\"},{\"Id\":\"cmsg_2\",\"Sequence\":2,\"Role\":\"Assistant\",\"Kind\":\"" + kind + "\",\"ContentText\":\"" + text + "\"}],\"HasMore\":false}";
        }

        private static SetupWizardScreen Current(TuiTestHost host)
        {
            host.PumpUntil(() => host.Tui.Shell.Screen is SetupWizardScreen);
            if (host.Tui.Shell.Screen is SetupWizardScreen screen) return screen;
            throw new AssertionException("current screen is " + (host.Tui.Shell.Screen?.GetType().Name ?? "null"));
        }

        private static bool Focused(SetupWizardActionBar bar, string label)
        {
            return bar.Scope.Focused is Button b && b.Label == label;
        }
    }
}
