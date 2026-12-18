namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Backlog item (W3.6) against a stubbed client: the form and save, header handoffs (Plan This opens a conversation on
    /// the item), links, and create mode.
    /// </summary>
    public sealed class TuiOpsBacklogItemSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Ops.BacklogItem";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "form_save", "Loads every field, edits, and saves the full payload", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = TuiCase.SignedIn(160, 50, "/backlog/obj_a", stub))
                {
                    BacklogItemScreen screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Item != null && host.Screen().Contains("Fix login")), "loaded\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "[Backlog Item]", "form tab");
                    AssertTrue(host.PumpUntil(() => host.Screen().Contains("DemoRepo (Core)")), "vessel select label\n" + host.Screen());
                    AssertFalse(screen.Form.IsDirty, "clean after load");
                    host.Type(" v2");
                    AssertTrue(screen.Form.IsDirty, "dirty after edit");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/objectives/obj_a") == 1), "update call");
                    ObjectiveUpsertRequest body = stub.LastBody<ObjectiveUpsertRequest>("PUT", "/api/v1/objectives/obj_a");
                    AssertEqual("Fix login v2", body.Title, "edited title");
                    AssertEqual("vsl_demo", String.Join(",", body.VesselIds ?? new List<string>()), "vessel scope kept");
                    AssertEqual("flt_1", String.Join(",", body.FleetIds ?? new List<string>()), "fleet scope kept");
                    AssertEqual("area:auth", String.Join(",", body.Tags ?? new List<string>()), "tags");
                    AssertEqual("Users can log in", String.Join(",", body.AcceptanceCriteria ?? new List<string>()), "acceptance criteria");
                    AssertEqual("msn_1", String.Join(",", body.MissionIds ?? new List<string>()), "links carried");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Text.Contains("Backlog item \"Fix login\" saved."))), "save toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "handoffs_and_links", "Plan This, Open In Dispatch, Draft Release, History, links, overview", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = TuiCase.SignedIn(160, 50, "/backlog/obj_a", stub))
                {
                    BacklogItemScreen screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Item != null), "loaded");
                    screen.SelectPanel("overview");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "GitHub Source", "github panel");
                    TuiCase.Contains(frame, "acme/demo#42", "source id");
                    AssertTrue(host.PumpUntil(() => host.Screen().Contains("Primary vessel DemoRepo is linked")), "vessel note");
                    host.Press("P");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.FullPath == "/conversations/cnv_plan"), "Plan This opens a conversation: " + host.Tui.Context.Router.Current!.FullPath);
                    ConversationCreateRequest plan = stub.LastBody<ConversationCreateRequest>("POST", "/api/v1/conversations");
                    AssertEqual("Fix login Planning", plan.Title, "conversation title");
                    AssertEqual("vsl_demo", plan.VesselId, "on the primary vessel");
                    AssertEqual("obj_a", plan.ObjectiveId, "about the backlog item");
                    host.Tui.Context.Router.Back();
                    screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Item != null), "reloaded");
                    screen.SelectPanel("overview");
                    host.Press("D");
                    string dispatch = Uri.UnescapeDataString(host.Tui.Context.Router.Current!.FullPath);
                    AssertTrue(dispatch.Contains("from=objective") && dispatch.Contains("pipelineName=Reviewed") && dispatch.Contains("Implement backlog item: Fix login") && dispatch.Contains("voyageTitle=Fix login"), "dispatch handoff: " + dispatch);
                    host.Tui.Context.Router.Back();
                    screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Item != null), "reloaded again");
                    screen.SelectPanel("overview");
                    host.Press("R");
                    string release = Uri.UnescapeDataString(host.Tui.Context.Router.Current!.FullPath);
                    AssertTrue(release.StartsWith("/releases/new?") && release.Contains("objectiveIds=obj_a") && release.Contains("Backlog-derived release notes for Fix login"), "release handoff: " + release);
                    host.Tui.Context.Router.Back();
                    screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Item != null), "reloaded third");
                    screen.SelectPanel("links");
                    AssertTrue(host.PumpUntil(() => host.Screen().Contains("msn_1")), "links\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Linked Vessels", "vessel link");
                    host.Press("down").Press("down").Press("down");
                    host.Press("enter");
                    AssertEqual("/missions/msn_1", host.Tui.Context.Router.Current!.FullPath, "Enter opens the linked mission");
                    host.Tui.Context.Router.Back();
                    screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Item != null), "reloaded fourth");
                    screen.SelectPanel("overview");
                    host.Press("H");
                    AssertTrue(host.Tui.Context.Router.Current!.FullPath.Contains("objectiveId=obj_a"), "history carries the id: " + host.Tui.Context.Router.Current!.FullPath);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "create_and_delete", "Create mode pre-fills the vessel and fleet; Delete confirms and returns", () =>
            {
                StubHttpHandler stub = Stub();
                using (TuiTestHost host = TuiCase.SignedIn(160, 50, "/backlog/new?vesselId=vsl_demo", stub))
                {
                    BacklogItemScreen screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.WaitForText("Create Backlog Item"), "create heading");
                    AssertTrue(host.PumpUntil(() => host.Screen().Contains("DemoRepo (Core)")), "vessel prefilled\n" + host.Screen());
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Backlog item title is required."), "title required");
                    host.Press("enter");
                    host.Type("Brand new item");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/objectives") == 1), "create call");
                    ObjectiveUpsertRequest body = stub.LastBody<ObjectiveUpsertRequest>("POST", "/api/v1/objectives");
                    AssertEqual("Brand new item", body.Title, "created title");
                    AssertEqual("vsl_demo", String.Join(",", body.VesselIds ?? new List<string>()), "vessel scope from query");
                    AssertEqual("flt_1", String.Join(",", body.FleetIds ?? new List<string>()), "fleet scope from query");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.FullPath == "/backlog/obj_new"), "opens the created item");
                    screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    host.Tui.Context.Router.Navigate("/objectives/obj_a");
                    screen = (BacklogItemScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => screen.Item != null), "objectives route loads");
                    screen.SelectPanel("overview");
                    host.Press("del");
                    TuiCase.Contains(host.Screen(), "snapshot history only.", "delete text");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("DELETE", "/api/v1/objectives/obj_a") == 1), "delete");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.FullPath.StartsWith("/dispatch")), "back to the backlog");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI backlog item", cases: cases);
        }

        internal static StubHttpHandler Stub()
        {
            StubHttpHandler stub = TuiOpsBacklogSuite.Stub();
            string item = TuiOpsBacklogSuite.Objective("obj_a", "Fix login", 1, "Draft", "Inbox", "",
                ",\"MissionIds\":[\"msn_1\"],\"SuggestedPipelineId\":\"ppl_1\",\"Description\":\"Login fails on retry\",\"SourceProvider\":\"GitHub\",\"SourceType\":\"Issue\",\"SourceId\":\"acme/demo#42\",\"SourceUrl\":\"https://github.com/acme/demo/issues/42\",\"ConversationIds\":[\"cnv_old\"]");
            item = item.Replace("\"MissionIds\":[],", "").Replace("\"ConversationIds\":[],", "");
            stub.Json("GET", "/api/v1/objectives/obj_a", item);
            stub.Json("PUT", "/api/v1/objectives/obj_a", item);
            stub.Json("POST", "/api/v1/conversations", "{\"Id\":\"cnv_plan\",\"Title\":\"Fix login Planning\",\"VesselId\":\"vsl_demo\",\"ObjectiveId\":\"obj_a\"}");
            stub.Json("GET", "/api/v1/objectives/obj_new", TuiOpsBacklogSuite.Objective("obj_new", "Brand new item", 4, "Draft", "Inbox", ""));
            return stub;
        }
    }
}
