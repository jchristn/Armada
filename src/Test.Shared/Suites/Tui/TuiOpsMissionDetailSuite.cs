namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Mission detail (W3.8) against a stubbed client: panels, landing preview, pull request, review resolution, edit,
    /// transition, land, delete, and the description and playbook panels.
    /// </summary>
    public sealed class TuiOpsMissionDetailSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Ops.MissionDetail";
        private const string _FollowerCancelled = "\"Standing\":{\"Reason\":\"The stage after it was cancelled.\",\"ReasonKey\":\"The stage after it was cancelled.\",\"NextStep\":\"Restart that stage, or cancel this one\",\"NextStepKey\":\"Restart that stage, or cancel this one\",\"Command\":\"armada mission restart msn_next\"}";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "panels", "Shows header actions, landing preview, pull request, fields, description, linked items, and playbooks", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(150, 50, "/missions/msn_r", Stub()))
                {
                    AssertTrue(host.WaitForText("Ready To Land"), "landing preview\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Fix tables", "heading");
                    TuiCase.Contains(frame, "[ Resolve Review R ]", "resolve review button");
                    TuiCase.Contains(frame, "[ Instructions i ]", "instructions button");
                    TuiCase.NotContains(frame, "Mark Complete M", "no mark complete with a review gate");
                    TuiCase.Contains(frame, "armada/fix-tables -> main", "preview branches");
                    TuiCase.Contains(frame, "No landing blockers are currently predicted for this mission.", "no blockers");
                    AssertTrue(host.WaitForText("acme/demo"), "pull request repository\n" + host.Screen());
                    AssertTrue(host.WaitForText("build  completed / success"), "pr check (loads after the pull request)\n" + host.Screen());
                    host.Press("/").Type("Waiting").Press("enter");
                    TuiCase.Contains(host.Screen(), "Waiting Review", "review gate field");
                    host.Press("]");
                    AssertTrue(host.WaitForText("Heading one"), "description markdown");
                    host.Press("]");
                    host.Press("]");
                    AssertTrue(host.WaitForText("Lint"), "linked check\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Staging deploy", "linked deployment");
                    host.Press("]");
                    AssertTrue(host.WaitForText("style.md"), "playbook snapshot");
                    TuiCase.Contains(host.Screen(), "Attach Into Worktree", "delivery mode");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "actions", "Resolve Review, Edit, Transition, Land, and Delete call the dashboard endpoints", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = TuiCase.SignedIn(150, 50, "/missions/msn_r", stub))
                {
                    AssertTrue(host.WaitForText("Ready To Land"), "loaded");
                    host.Press("R");
                    AssertTrue(host.WaitForText("Choose how to resolve this review gate."), "resolve dialog");
                    host.Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/missions/msn_r/review/approve") == 1), "approve");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Severity == NotificationSeverityEnum.Success && t.Text.Contains("Review approved for \"Fix tables\"."))), "approve toast");
                    host.Press("e");
                    AssertTrue(host.WaitForText("Edit Mission"), "edit dialog");
                    host.Press("ctrl+u").Type("Fix tables v2");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/missions/msn_r") >= 1), "update call");
                    StubRequest update = stub.Last("PUT", "/api/v1/missions/msn_r");
                    Armada.Core.Models.Mission updated = update.BodyAs<Armada.Core.Models.Mission>();
                    AssertEqual("Fix tables v2", updated.Title, "edited title: " + update.Body);
                    AssertEqual("vsl_demo", updated.VesselId, "full record keeps the vessel: " + update.Body);
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Severity == NotificationSeverityEnum.Success && t.Text.Contains("Mission \"Fix tables v2\" saved."))), "save toast");
                    host.Press("t");
                    AssertTrue(host.WaitForText("Transition Mission Status"), "transition");
                    TuiCase.Contains(host.Screen(), "Current status: Review", "current status");
                    host.Press("enter").Type("LandingFailed").Press("enter");
                    TuiOpsMissionsSuite.Settle(host);
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.Saw("PUT", "/api/v1/missions/msn_r/status", r => r.TryBodyAs<Armada.Client.Models.TransitionRequest>()?.Status == "LandingFailed")), "transition to LandingFailed (detail offers it)");
                    host.Press("d");
                    AssertTrue(host.WaitForText("+new line"), "diff\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Diff: Fix tables", "diff title");
                    host.Press("esc");
                    host.Press("i");
                    AssertTrue(host.WaitForText("Instructions: CLAUDE.md"), "instructions");
                    host.Press("esc");
                    host.Press("del");
                    TuiCase.Contains(host.Screen(), "Permanently delete mission", "delete text");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("DELETE", "/api/v1/missions/msn_r") == 1), "delete");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path == "/missions"), "back to missions");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "land_and_complete", "Land shows for WorkProduced; Mark Complete for Review without a gate; Run Check hands off", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("GET", "/api/v1/missions/msn_w", "{\"Id\":\"msn_w\",\"Title\":\"Ship it\",\"Status\":\"WorkProduced\",\"VesselId\":\"vsl_demo\",\"BranchName\":\"armada/ship\",\"Priority\":100,\"CreatedUtc\":\"2026-10-04T08:00:00Z\",\"LastUpdateUtc\":\"2026-10-04T08:00:00Z\"}");
                stub.Json("GET", "/api/v1/missions/msn_w/landing-preview", "{\"VesselId\":\"vsl_demo\",\"TargetBranch\":\"main\",\"BranchCategory\":\"Feature\",\"IsReadyToLand\":false,\"Issues\":[{\"Code\":\"dirty\",\"Severity\":\"Warning\",\"Title\":\"Checks missing\",\"Message\":\"Run the build first\"}]}");
                stub.Json("POST", "/api/v1/missions/msn_w/retry-landing", "{\"Success\":true}");
                stub.Json("GET", "/api/v1/missions/msn_c", "{\"Id\":\"msn_c\",\"Title\":\"Docs\",\"Status\":\"Review\",\"RequiresReview\":false,\"Priority\":100,\"CreatedUtc\":\"2026-10-04T08:00:00Z\",\"LastUpdateUtc\":\"2026-10-04T08:00:00Z\"}");
                stub.Json("PUT", "/api/v1/missions/msn_c/status", "{\"Id\":\"msn_c\",\"Title\":\"Docs\",\"Status\":\"Complete\"}");
                using (TuiTestHost host = TuiCase.SignedIn(150, 50, "/missions/msn_w", stub))
                {
                    AssertTrue(host.WaitForText("Checks missing"), "issue shown\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Needs Review", "not ready");
                    TuiCase.Contains(host.Screen(), "[ Land L ]", "land button");
                    host.Press("L");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/missions/msn_w/retry-landing") == 1), "land call");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Severity == NotificationSeverityEnum.Success && t.Text.Contains("Landing succeeded! Mission status updated."))), "land toast");
                    host.Press("k");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path == "/delivery"), "run check handoff");
                    AssertEqual("msn_w", host.Tui.Context.Router.Current!.Query["missionId"], "mission id handed off");
                    AssertEqual("armada/ship", host.Tui.Context.Router.Current!.Query["branchName"], "branch handed off");
                    host.Tui.Context.Navigate("/missions/msn_c");
                    AssertTrue(host.WaitForText("[ Mark Complete M ]"), "mark complete\n" + host.Screen());
                    host.Press("M");
                    TuiCase.Contains(host.Screen(), "graduate out of Review", "mark complete text");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/missions/msn_c/status") == 1), "complete transition");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "pending_blocker", "A Pending mission shows why it waits and is not Ready To Land (F11)", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("GET", "/api/v1/missions/msn_p", "{\"Id\":\"msn_p\",\"Title\":\"Queued work\",\"Status\":\"Pending\",\"VesselId\":\"vsl_demo\",\"Priority\":100,\"CreatedUtc\":\"2026-10-04T08:00:00Z\",\"LastUpdateUtc\":\"2026-10-04T08:00:00Z\"," +
                    "\"AssignmentBlocker\":{\"Reason\":\"NoIdleCaptain\",\"Summary\":\"Waiting for a captain: claude-1 is refining backlog item 'Add retries'.\",\"BlockingMissionIds\":[],\"Captains\":[{\"CaptainId\":\"cpt_1\",\"CaptainName\":\"claude-1\",\"State\":\"Refining\",\"Detail\":\"refining backlog item 'Add retries'\",\"RefinementSessionId\":\"ors_1\",\"ObjectiveId\":\"obj_1\"}],\"ComputedUtc\":\"2026-10-04T08:00:00Z\"}}");
                stub.Json("GET", "/api/v1/missions/msn_p/landing-preview", "{\"VesselId\":\"vsl_demo\",\"TargetBranch\":\"main\",\"BranchCategory\":\"Unknown\",\"IsReadyToLand\":false,\"MissionStatus\":\"Pending\",\"Issues\":[{\"Code\":\"mission_not_landable\",\"Severity\":\"Warning\",\"Title\":\"Mission is not in a landing state\",\"Message\":\"Pending\"}]}");
                using (TuiTestHost host = TuiCase.SignedIn(150, 50, "/missions/msn_p", stub))
                {
                    AssertTrue(host.WaitForText("Why This Mission Is Waiting"), "blocker section\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Waiting for a captain: claude-1 is refining backlog item 'Add retries'.", "summary");
                    TuiCase.Contains(frame, "claude-1: refining backlog item 'Add retries'", "captain line");
                    AssertTrue(host.WaitForText("Not Ready Yet"), "status-aware pill\n" + host.Screen());
                    TuiCase.NotContains(host.Screen(), "Ready To Land", "never Ready To Land while Pending");
                    TuiCase.NotContains(host.Screen(), "[ Land L ]", "no Land for Pending");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "plan_change_wait", "A mission that waits for a plan change says so and who holds it", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("GET", "/api/v1/missions/msn_a", "{\"Id\":\"msn_a\",\"Title\":\"Slice one\",\"Status\":\"AwaitingAmendment\",\"VesselId\":\"vsl_demo\",\"Priority\":100,\"CreatedUtc\":\"2026-10-04T08:00:00Z\",\"LastUpdateUtc\":\"2026-10-04T08:00:00Z\"," +
                    "\"AssignmentBlocker\":{\"Reason\":\"AwaitingAmendment\",\"Summary\":\"english\",\"SummaryKey\":\"Finding {{finding}} says the plan is wrong. {{holder}} is answering it in mission {{mission}}.\",\"SummaryParams\":{\"finding\":\"fnd_1\",\"holder\":\"Planner Ana\",\"mission\":\"msn_plan\"},\"BlockingMissionIds\":[\"msn_plan\"],\"Captains\":[],\"ComputedUtc\":\"2026-10-04T08:00:00Z\"}}");
                using (TuiTestHost host = TuiCase.SignedIn(150, 50, "/missions/msn_a", stub))
                {
                    AssertTrue(host.WaitForText("Why This Mission Is Waiting"), "blocker section\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Planner Ana is answering it in mission msn_plan.", "who holds it");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "manual_landing_merge", "Landing Mode None offers Merge in Manage Branches with the mission branch preselected, not Land (F12)", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("GET", "/api/v1/missions/msn_m", "{\"Id\":\"msn_m\",\"Title\":\"Manual work\",\"Status\":\"WorkProduced\",\"VesselId\":\"vsl_demo\",\"BranchName\":\"armada/manual\",\"Priority\":100,\"CreatedUtc\":\"2026-10-04T08:00:00Z\",\"LastUpdateUtc\":\"2026-10-04T08:00:00Z\"}");
                stub.Json("GET", "/api/v1/missions/msn_m/landing-preview", "{\"VesselId\":\"vsl_demo\",\"SourceBranch\":\"armada/manual\",\"TargetBranch\":\"main\",\"BranchCategory\":\"Feature\",\"LandingMode\":\"None\",\"EffectiveLandingMode\":\"None\",\"ManualLandingOnly\":true,\"MissionStatus\":\"WorkProduced\",\"IsReadyToLand\":false,\"Issues\":[]}");
                stub.Json("POST", "/api/v1/vessels/vsl_demo/branches/enumerate", "{\"VesselId\":\"vsl_demo\",\"DefaultBranch\":\"main\",\"MaxResults\":1000,\"TotalRecords\":2,\"Objects\":[{\"Name\":\"main\",\"IsDefault\":true},{\"Name\":\"armada/manual\",\"Ahead\":1}]}");
                stub.Json("POST", "/api/v1/vessels/vsl_demo/branches/merge", "{\"VesselId\":\"vsl_demo\",\"Merged\":true,\"Pushed\":true}");
                using (TuiTestHost host = TuiCase.SignedIn(150, 50, "/missions/msn_m", stub))
                {
                    AssertTrue(host.WaitForText("Merge in Manage Branches"), "manual merge action\n" + host.Screen());
                    AssertTrue(host.WaitForText("Merge By Hand"), "pill\n" + host.Screen());
                    TuiCase.NotContains(host.Screen(), "[ Land L ]", "no Land when landing is manual only");
                    host.Press("b");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "branches dialog");
                    Armada.Tui.Screens.Build.VesselBranchesDialog branches = (Armada.Tui.Screens.Build.VesselBranchesDialog)host.App.Modals.Top!;
                    AssertTrue(host.PumpUntil(() => branches.Branches.Count == 2), "branches loaded");
                    AssertEqual("armada/manual", branches.Source.Value, "mission branch preselected");
                    AssertEqual("main", branches.Target.Value, "target preselected");
                    branches.Merge();
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/vessels/vsl_demo/branches/merge") == 1), "merge call");
                    Armada.Core.Models.BranchMergeRequest merge = stub.LastBody<Armada.Core.Models.BranchMergeRequest>("POST", "/api/v1/vessels/vsl_demo/branches/merge");
                    AssertEqual("armada/manual", merge.Source, "merge source");
                    AssertEqual("main", merge.Target, "merge target");
                    int missionReads = stub.CountFor("GET", "/api/v1/missions/msn_m");
                    host.Press("esc");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("GET", "/api/v1/missions/msn_m") > missionReads), "mission reloads after the dialog closes");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "standing_follower_cancelled", "A finished stage whose next stage was cancelled shows the reason, the next step and the command above everything else, and nothing new without Standing (SU-3)", () =>
            {
                string plain = Overview(150, StandingMission("WorkProduced", null));
                TuiCase.NotContains(plain, "Next step", "no standing, no next step");
                TuiCase.NotContains(plain, "Command", "no standing, no command");
                TuiCase.NotContains(plain, "Reason", "no standing, no reason");
                AssertEqual(Row("Reason", "The stage after it was cancelled.") + "\n" + Row("Next step", "Restart that stage, or cancel this one") + "\n"
                    + Row("Command", "armada mission restart msn_next") + "\n\n" + plain, Overview(150, StandingMission("WorkProduced", _FollowerCancelled)), "the rest of the screen is unchanged");

                string working = Overview(150, StandingMission("InProgress", "\"Standing\":{\"NextStep\":\"The captain works on it\",\"NextStepKey\":\"The captain works on it\"}"));
                AssertTrue(working.StartsWith(Row("Next step", "The captain works on it") + "\n\n", StringComparison.Ordinal), "no reason and no command\n" + working);

                string failed = Overview(150, StandingMission("LandingFailed", "\"FailureReason\":\"Merge conflict in a.cs\",\"Standing\":{\"Reason\":\"Merge conflict in a.cs\",\"NextStep\":\"Retry the landing\",\"Command\":\"armada mission retry-landing msn_s\"}"));
                AssertEqual(1, Count(failed, "Merge conflict in a.cs"), "the failure reason is said once\n" + failed);
                TuiCase.Contains(failed, Row("Next step", "Retry the landing"), "next step of a failed landing");
            }));

            cases.Add(TuiCase.Sync(Suite, "standing_with_blocker", "Under an assignment blocker the standing adds only what the blocker does not say (SU-3)", () =>
            {
                const string blocker = "\"AssignmentBlocker\":{\"Reason\":\"NoIdleCaptain\",\"Summary\":\"Every captain is busy.\",\"Advice\":[{0}],\"BlockingMissionIds\":[],\"Captains\":[]},\"Standing\":{\"Reason\":\"Every captain is busy.\",\"NextStep\":\"{1}\"}";
                string advised = Overview(150, StandingMission("Pending", blocker.Replace("{0}", "{\"Text\":\"Add a captain.\"},{\"Text\":\"Raise the limit.\"}").Replace("{1}", "Add a captain.")));
                AssertEqual(1, Count(advised, "Why This Mission Is Waiting"), "blocker section\n" + advised);
                AssertEqual(1, Count(advised, "Every captain is busy."), "the reason is said once\n" + advised);
                AssertEqual(1, Count(advised, "Add a captain."), "the next step is said once\n" + advised);
                TuiCase.Contains(advised, "Raise the limit.", "the other advice stays");
                AssertEqual(1, Count(advised, "Next step"), "one label for the next steps\n" + advised);

                string plain = Overview(150, StandingMission("Pending", blocker.Replace("{0}", "").Replace("{1}", "Starts when a captain takes it")));
                AssertEqual(1, Count(plain, "Every captain is busy."), "the reason is said once without advice\n" + plain);
                TuiCase.Contains(plain, "Every captain is busy.\n" + Row("Next step", "Starts when a captain takes it"), "the next step follows the blocker");
            }));

            cases.Add(TuiCase.Sync(Suite, "standing_translated", "The standing is worded from its keys and values, and an unknown key shows the English text (SU-3)", () =>
            {
                string standing = "\"Standing\":{\"Reason\":\"None of the 3 stages after it can run.\",\"ReasonKey\":\"None of the {{count}} stages after it can run.\",\"ReasonParams\":{\"count\":\"3\"},"
                    + "\"NextStep\":\"Ask the new team\",\"NextStepKey\":\"standing.future_step\",\"Command\":\"armada inbox\"}";
                I18nLocalePack pack = new I18nLocalePack();
                pack.Phrases = new Dictionary<string, string>
                {
                    ["Reason"] = "Grund",
                    ["Next step"] = "Weiter",
                    ["Command"] = "Befehl",
                    ["None of the {{count}} stages after it can run."] = "Keine der {{count}} Stages danach kann laufen."
                };
                I18nCatalog catalog = new I18nCatalog();
                catalog.Locales["de"] = pack;
                string german = Overview(150, StandingMission("WorkProduced", standing), catalog);
                TuiCase.Contains(german, Row("Grund", "Keine der 3 Stages danach kann laufen."), "reason from its key and values");
                TuiCase.Contains(german, Row("Weiter", "Ask the new team"), "unknown key");
                TuiCase.Contains(german, Row("Befehl", "armada inbox"), "the command is never translated");
                TuiCase.NotContains(german, "standing.future_step", "never the key");
                TuiCase.Contains(Overview(150, StandingMission("WorkProduced", standing)), Row("Next step", "Ask the new team"), "unknown key in English");
            }));

            cases.Add(TuiCase.Sync(Suite, "standing_narrow", "A narrow terminal wraps the standing and cuts nothing (SU-3)", () =>
            {
                const string reason = "The stage after it was cancelled by a person who wanted another order of the work.";
                const string next = "Restart that stage with a longer stage budget, or cancel this one and start again.";
                const string command = "armada mission restart msn_next_with_a_long_id_0123456789 --stage-budget <minutes>";
                StubHttpHandler stub = Stub();
                stub.Json("GET", "/api/v1/missions/msn_s", StandingMission("WorkProduced", "\"Standing\":{\"Reason\":\"" + reason + "\",\"NextStep\":\"" + next + "\",\"Command\":\"" + command + "\"}"));
                // The smallest terminal the TUI draws in.
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/missions/msn_s", stub))
                {
                    AssertTrue(host.WaitForText("Next step"), "next step\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.NotContains(frame, reason, "too long for one line");
                    string words = String.Join(" ", frame.Split(new[] { ' ', '\n', '\r', '\u2503', '|' }, StringSplitOptions.RemoveEmptyEntries));
                    TuiCase.Contains(words, "Reason " + reason + " Next step " + next + " Command " + command, "every word is on the screen");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI mission detail", cases: cases);
        }

        private static string StandingMission(string status, string? more)
        {
            return "{\"Id\":\"msn_s\",\"Title\":\"Build it\",\"Status\":\"" + status + "\",\"VesselId\":\"vsl_demo\",\"Priority\":100,\"CreatedUtc\":\"2026-10-04T08:00:00Z\",\"LastUpdateUtc\":\"2026-10-04T08:00:00Z\""
                + (more == null ? "" : "," + more) + "}";
        }

        // The overview panel of msn_s, once its landing preview has answered, in English or in the German of a catalog.
        private static string Overview(int width, string mission, I18nCatalog? german = null)
        {
            StubHttpHandler stub = Stub();
            stub.Json("GET", "/api/v1/missions/msn_s", mission);
            stub.Json("GET", "/api/v1/missions/msn_s/landing-preview", "{\"VesselId\":\"vsl_demo\",\"SourceBranch\":\"armada/s\",\"TargetBranch\":\"main\",\"BranchCategory\":\"Feature\",\"IsReadyToLand\":true,\"Issues\":[]}");
            using (TuiTestHost host = TuiCase.SignedIn(width, 50, "/missions/msn_s", stub))
            {
                if (german != null)
                {
                    LocalizationService loc = host.Tui.Context.Loc;
                    loc.SetCatalog(german);
                    loc.SetLocale("de");
                }

                AssertTrue(host.WaitForText("armada/s -> main"), "overview\n" + host.Screen());
                MissionScreen screen = (MissionScreen)host.Tui.Shell.Screen!;
                screen.Overview.Invalidate();
                host.Screen();
                return screen.Overview.PlainText;
            }
        }

        private static string Row(string label, string value)
        {
            return label.PadRight(22) + value;
        }

        private static int Count(string text, string part)
        {
            return text.Split(part).Length - 1;
        }

        internal static StubHttpHandler Stub()
        {
            StubHttpHandler stub = TuiFixtures.SignedInServer();
            stub.Json("GET", "/api/v1/missions/msn_r", "{\"Id\":\"msn_r\",\"Title\":\"Fix tables\",\"Description\":\"# Heading one\\n\\nSome *text*.\",\"Status\":\"Review\",\"RequiresReview\":true,\"Priority\":100,\"VesselId\":\"vsl_demo\",\"CaptainId\":\"cpt_1\",\"VoyageId\":\"vyg_1\",\"BranchName\":\"armada/fix-tables\",\"PrUrl\":\"https://github.com/acme/demo/pull/7\",\"CreatedUtc\":\"2026-10-04T10:00:00Z\",\"LastUpdateUtc\":\"2026-10-04T10:00:00Z\"," +
                "\"PlaybookSnapshots\":[{\"FileName\":\"style.md\",\"Description\":\"House style\",\"Content\":\"Use tabs.\",\"DeliveryMode\":\"AttachIntoWorktree\"}]}");
            stub.Json("GET", "/api/v1/missions/msn_r/landing-preview", "{\"VesselId\":\"vsl_demo\",\"SourceBranch\":\"armada/fix-tables\",\"TargetBranch\":\"main\",\"BranchCategory\":\"Feature\",\"IsReadyToLand\":true,\"Issues\":[]}");
            stub.Json("GET", "/api/v1/missions/msn_r/github/pull-request", "{\"Repository\":\"acme/demo\",\"Number\":7,\"Url\":\"https://github.com/acme/demo/pull/7\",\"Title\":\"Fix tables\",\"State\":\"open\",\"ReviewStatus\":\"Approved\",\"BaseRefName\":\"main\",\"HeadRefName\":\"armada/fix-tables\",\"ReviewCount\":1,\"CheckCount\":1}");
            stub.Json("POST", "/api/v1/missions/msn_r/github/pull-request/reviews/enumerate", StubHttpHandler.PageJson("[{\"ReviewerLogin\":\"octo\",\"State\":\"APPROVED\"}]"));
            stub.Json("POST", "/api/v1/missions/msn_r/github/pull-request/checks/enumerate", StubHttpHandler.PageJson("[{\"Name\":\"build\",\"Status\":\"completed\",\"Conclusion\":\"success\"}]"));
            stub.Json("GET", "/api/v1/check-runs", "{\"Success\":true,\"Objects\":[{\"Id\":\"chk_1\",\"Label\":\"Lint\",\"Type\":\"Lint\",\"Status\":\"Passed\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/deployments", "{\"Success\":true,\"Objects\":[{\"Id\":\"dpl_1\",\"Title\":\"Staging deploy\",\"EnvironmentName\":\"staging\",\"Status\":\"Succeeded\",\"VerificationStatus\":\"Passed\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/vessels", "{\"Success\":true,\"Objects\":[{\"Id\":\"vsl_demo\",\"Name\":\"DemoRepo\",\"DefaultBranch\":\"main\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/captains", "{\"Success\":true,\"Objects\":[{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\"}],\"TotalRecords\":1}");
            stub.Json("POST", "/api/v1/missions/msn_r/review/approve", "{\"Id\":\"msn_r\",\"Title\":\"Fix tables\"}");
            stub.Json("PUT", "/api/v1/missions/msn_r", "{\"Id\":\"msn_r\",\"Title\":\"Fix tables v2\"}");
            stub.Json("PUT", "/api/v1/missions/msn_r/status", "{\"Id\":\"msn_r\",\"Title\":\"Fix tables\",\"Status\":\"LandingFailed\"}");
            stub.Json("GET", "/api/v1/missions/msn_r/diff", "{\"Diff\":\"diff --git a/x b/x\\n+new line\\n\"}");
            stub.Json("GET", "/api/v1/missions/msn_r/instructions", "{\"FileName\":\"CLAUDE.md\",\"Content\":\"# Do the thing\"}");
            stub.On("DELETE", "/api/v1/missions/msn_r", b => StubHttpHandler.Response(HttpStatusCode.NoContent, ""));
            stub.Json("GET", "/api/v1/missions/summaries", "{\"Success\":true,\"Objects\":[],\"TotalRecords\":0}");
            stub.Json("GET", "/api/v1/voyages", "{\"Success\":true,\"Objects\":[],\"TotalRecords\":0}");
            stub.Json("GET", "/api/v1/users", "{\"Success\":true,\"Objects\":[],\"TotalRecords\":0}");
            return stub;
        }
    }
}
