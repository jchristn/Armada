namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Theming;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The executives in the terminal (AG-2.38): the old addresses, the last route, freezing and releasing, the one Needs You
    /// screen at 80x24 without color, showing a token, a new executive, lineages, agent acts, freezes and authority.
    /// </summary>
    public sealed class TuiExecutivesSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Executives";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "old_addresses", "/ask opens the executives, /approvals the decisions, and the Credentials tab the Access tab", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/ask/ath_1"))
                {
                    AssertEqual("/conversations/ath_1", host.Tui.Context.Router.Current!.FullPath, "a conversation");
                    host.Tui.Context.Navigate("/approvals");
                    AssertEqual("/inbox?tier=decision", host.Tui.Context.Router.Current!.FullPath, "the decisions");
                    host.Tui.Context.Navigate("/server?tab=credentials");
                    AssertEqual("access", host.Tui.Context.Router.Current!.Tab?.Key, "the Access tab");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "last_route_gone", "A remembered route that no longer exists opens Home instead of Not Found", () =>
            {
                using (TuiTestHost host = new TuiTestHost(100, 30, TuiOpsHomeSuite.Stub(), "http://127.0.0.1:9", o => { o.Token = "tok_env"; o.StartRoute = null; }))
                {
                    host.Tui.Context.Prefs.Current.LastRoute = "/no-such-page";
                    host.Start();
                    AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen != null), "signed in");
                    AssertEqual("/", host.Tui.Context.Router.Current!.Path, "Home");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "freeze_and_status", "F4 asks what to freeze and why, counts what it holds, and freezes after the confirmation; the status line says so", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("POST", "/api/v1/freezes/preview", "{\"Work\":{\"HeldCount\":3,\"RunningCount\":1}}");
                stub.Json("POST", "/api/v1/freezes", "{\"Freeze\":{\"Id\":\"frz_1\",\"Scope\":\"Tenant\",\"Reason\":\"Bad deploy\"},\"Work\":{\"HeldCount\":3,\"RunningCount\":1},\"Failures\":[]}");
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/missions", stub))
                {
                    host.Press("f4");
                    AssertTrue(host.WaitForText("What to freeze"), "the form\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "All work", "the nearest choice outside an employee");
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Say why"), "a reason is required\n" + host.Screen());
                    host.Press("tab").Type("Bad deploy").Press("ctrl+s");
                    AssertTrue(host.WaitForText("Waiting work that does not start: 3."), "the count\n" + host.Screen());
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/freezes"), "nothing frozen before the confirmation");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/freezes") == 1), "frozen");
                    FreezeRequest sent = stub.LastBody<FreezeRequest>("POST", "/api/v1/freezes");
                    AssertEqual(FreezeScopeEnum.Tenant, sent.Scope, "scope");
                    AssertEqual("Bad deploy", sent.Reason, "reason");
                    AssertFalse(sent.Cancel, "running work goes on");
                    stub.Page("/api/v1/freezes/enumerate", "[{\"Id\":\"frz_1\",\"Scope\":\"Tenant\",\"Reason\":\"Bad deploy\",\"CreatedUtc\":\"2026-12-01T00:00:00Z\"}]");
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    host.Tui.Context.Theme.Apply(ThemeModeEnum.HighContrast);
                    AssertTrue(host.WaitForText("[Frozen: All work]"), "the status line names it in text\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "needs_you_80x24", "Needs You at 80x24 without color: groups, two-line rows with their keys, the decisions filter, and snooze", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Page("/api/v1/inbox/enumerate", "[" +
                    "{\"Id\":\"inb_1\",\"Kind\":\"review\",\"Severity\":\"Warning\",\"Title\":\"Review: Fix tables\",\"EntityName\":\"Fix tables\",\"EntityType\":\"mission\",\"EntityId\":\"msn_r\",\"Href\":\"/missions/msn_r\"}," +
                    "{\"Id\":\"inb_2\",\"Kind\":\"failed\",\"Severity\":\"Warning\",\"Title\":\"Failed: Other\",\"EntityName\":\"Other\",\"EntityType\":\"mission\",\"EntityId\":\"msn_f\",\"Href\":\"/missions/msn_f\"}]");
                stub.Json("POST", "/api/v1/inbox/inb_2/snooze", "{}");
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/inbox", stub))
                {
                    host.Tui.Context.Theme.Apply(ThemeModeEnum.HighContrast);
                    AssertTrue(host.WaitForText("Fix tables"), "listed\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Waiting for your approval (1)", "decisions first");
                    TuiCase.Contains(frame, "Needs intervention (1)", "then problems");
                    TuiCase.Contains(frame, "[Approve] a", "a decision key on the row");
                    InboxScreen screen = (InboxScreen)host.Tui.Shell.Screen!;
                    AssertEqual(ApprovalKindEnum.MissionReview, screen.Current()?.Kind, "the decision is selected");
                    host.Press("down");
                    AssertEqual(ApprovalKindEnum.FailedMission, screen.Current()?.Kind, "the failed mission");
                    host.Press("z");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/inbox/inb_2/snooze") == 1), "snoozed");
                    host.Press("f");
                    AssertEqual("/inbox?tier=decision", host.Tui.Context.Router.Current!.FullPath, "f shows only the decisions");
                    AssertTrue(host.WaitForText("Decisions only"), "the heading says so\n" + host.Screen());
                    TuiCase.NotContains(host.Screen(), "Needs intervention", "no problems");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "show_token", "A token is shown after a reason and closes by itself", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/credentials", "{\"Objects\":[{\"Id\":\"crd_1\",\"TenantId\":\"ten_default\",\"UserId\":\"usr_admin\",\"Name\":\"CI token\",\"Kind\":\"Harness\",\"BearerToken\":\"****WXYZ\",\"Active\":true}],\"TotalRecords\":1}");
                stub.Json("GET", "/api/v1/tenants", "{\"Objects\":[{\"Id\":\"ten_default\",\"Name\":\"Default Tenant\",\"Active\":true}],\"TotalRecords\":1}");
                stub.Json("POST", "/api/v1/credentials/crd_1/reveal", "{\"RevealId\":\"rvl_1\",\"CredentialId\":\"crd_1\",\"BearerToken\":\"secret-token-123\"}");
                using (TuiTestHost host = TuiCase.SignedIn(100, 30, "/server?tab=access", stub))
                {
                    AccessScreen screen = (AccessScreen)((HubScreen)((HubScreen)host.Tui.Shell.Screen!).Content!).Content!;
                    AssertTrue(host.WaitForText("CI token"), "listed\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Agent", "the kind");
                    screen.Tokens.ShownFor = TimeSpan.FromMilliseconds(400);
                    host.Press("v");
                    AssertTrue(host.WaitForText("The Admiral records who looked"), "asks why\n" + host.Screen());
                    host.Type("rotate the CI secret").Press("enter");
                    AssertTrue(host.WaitForText("secret-token-123"), "shown\n" + host.Screen());
                    AssertEqual("rotate the CI secret", stub.LastBody<RevealBody>("POST", "/api/v1/credentials/crd_1/reveal").Reason, "the reason is sent");
                    AssertTrue(host.PumpUntil(() => !host.Screen().Contains("secret-token-123", StringComparison.Ordinal), 5000), "closed by itself");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "new_executive", "A new executive at 80x24: a starting point sets the permissions, a place is required, and it is created after a confirmation", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/executives/templates", "{\"Templates\":[]}");
                stub.Json("POST", "/api/v1/executives/preview", "{\"Lines\":[{\"Kind\":\"Dispatch\",\"WithoutAsking\":true}],\"NotCovered\":[]}");
                stub.Json("POST", "/api/v1/executives", "{\"Id\":\"emp_9\",\"Name\":\"Scout\"}");
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/executives/new", stub))
                {
                    ExecutiveCreateScreen screen = (ExecutiveCreateScreen)host.Tui.Shell.Screen!;
                    TuiCase.Contains(host.Screen(), "Start from", "the form fits");
                    screen.Name.Value = "Scout";
                    screen.Point.Choose(screen.Point.Options.First(o => o.Value == "Dispatch"));
                    host.Pump();
                    AssertEqual("Dispatch,ChoosePipeline,ChooseCaptain", String.Join(",", screen.Permissions.Values), "the starting point's permissions");
                    AssertEqual("Choose where it may work: a fleet, a vessel, or all of them.", screen.Draft().Problem(), "a place is needed");
                    screen.Create();
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/executives"), "not created without a place");
                    screen.Place.Choose(screen.Place.Options.First(o => o.Value == "any"));
                    host.Pump();
                    AssertNull(screen.Draft().Problem(), "complete");
                    screen.Create();
                    AssertTrue(host.WaitForText("You are asked for your password"), "the confirmation\n" + host.Screen());
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/executives") == 1), "created");
                    ExecutiveCreateRequest sent = stub.LastBody<ExecutiveCreateRequest>("POST", "/api/v1/executives");
                    AssertEqual(ExecutiveStartingPointEnum.Dispatch, sent.StartingPoint, "starting point");
                    AssertEqual("*", sent.Reach.Single().Value, "everywhere");
                    AssertEqual(0, sent.Authority.Count, "a starting point sends no single permissions");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.FullPath == "/employees/emp_9?tab=authority"), "its Authority tab");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "new_executive_order", "The template's standing order is shown before the executive is created, in this computer's time zone, and starts only when asked", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/executives/templates", ArmadaJson.Serialize(new ExecutiveTemplateList
                {
                    Templates = new List<ExecutiveTemplate> { new ExecutiveTemplate { Id = "Desk", Title = "Release desk", Description = "Ships.", StandingOrder = new StandingOrderDefinition { Title = "What waits to ship", Objective = "Know what landed.", Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "0 7 * * 1-5" } } }
                }));
                stub.Json("POST", "/api/v1/executives/preview", "{\"Lines\":[],\"NotCovered\":[]}");
                stub.Json("POST", "/api/v1/executives", "{\"Id\":\"emp_9\",\"Name\":\"Scout\"}");
                using (TuiTestHost host = TuiCase.SignedIn(100, 30, "/executives/new", stub))
                {
                    ExecutiveCreateScreen screen = (ExecutiveCreateScreen)host.Tui.Shell.Screen!;
                    AssertFalse(screen.StartOrder.Visible, "a blank one has no order");
                    AssertTrue(host.PumpUntil(() => screen.Template.Options.Count == 2), "templates");
                    screen.Template.Choose(screen.Template.Options.First(o => o.Value == "Desk"));
                    host.Pump();
                    AssertTrue(screen.StartOrder.Visible, "offered");
                    screen.Name.Value = "Scout";
                    screen.Create();
                    AssertTrue(host.WaitForText("What waits to ship"), "the confirmation names it\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "draft", "and says that it does not start");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/executives") == 1), "created");
                    ExecutiveCreateRequest sent = stub.LastBody<ExecutiveCreateRequest>("POST", "/api/v1/executives");
                    AssertFalse(sent.StartStandingOrder, "a draft");
                    AssertFalse(String.IsNullOrEmpty(sent.StandingOrder?.TimeZone), "the person's time zone");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "lineage_and_acts", "A lineage lists its missions and limits; Agent Acts filters by employee and takes a permission back", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/lineages/lin_1", "{\"Lineage\":{\"Id\":\"lin_1\",\"State\":\"Open\",\"RootKind\":\"Person\"},\"RootTotals\":{\"Missions\":2,\"Turns\":5,\"HighestHop\":1}," +
                    "\"Missions\":[{\"Id\":\"msn_1\",\"Title\":\"Add tests\",\"Status\":\"Complete\"}],\"GuardEvents\":[{\"Id\":\"gev_1\",\"Detail\":\"Lineage work limit reached\"}]}");
                stub.Page("/api/v1/audit/agents/enumerate", "[{\"Id\":\"act_1\",\"EmployeeId\":\"emp_1\",\"Tool\":\"dispatch\",\"Decision\":\"NeedsApproval\",\"Result\":\"NotPerformed\",\"AuthorityItemId\":\"aut_1\"}]");
                stub.Json("DELETE", "/api/v1/employees/emp_1/authority/aut_1", "{\"Id\":\"aut_1\",\"State\":\"Revoked\"}");
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/lineages/lin_1", stub))
                {
                    AssertTrue(host.WaitForText("Add tests"), "the mission\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Steps from the request", "the totals");
                    host.Tui.Context.Navigate("/activity?source=agent-acts&employee=emp_1");
                    AssertTrue(host.WaitForText("Had to ask"), "the act\n" + host.Screen());
                    AssertEqual("emp_1", stub.LastBody<AgentActQuery>("POST", "/api/v1/audit/agents/enumerate").EmployeeId, "filtered by employee");
                    host.Press("t");
                    AssertTrue(host.WaitForText("Take back this permission?"), "asks first\n" + host.Screen());
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("DELETE", "/api/v1/employees/emp_1/authority/aut_1") == 1), "taken back");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "freezes_release", "The Freezes tab lists what is frozen and releases one with a reason", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Page("/api/v1/freezes/enumerate", "[{\"Id\":\"frz_1\",\"Scope\":\"Tenant\",\"Reason\":\"Bad deploy\",\"CreatedUtc\":\"2026-12-01T00:00:00Z\"}]");
                stub.Json("POST", "/api/v1/freezes/frz_1/release", "{\"Id\":\"frz_1\",\"Scope\":\"Tenant\"}");
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/server?tab=guards", stub))
                {
                    AssertTrue(host.WaitForText("Bad deploy"), "listed\n" + host.Screen());
                    host.Press("r");
                    AssertTrue(host.WaitForText("Waiting missions start again."), "the form\n" + host.Screen());
                    host.Type("fixed").Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/freezes/frz_1/release") == 1), "released");
                    AssertEqual("fixed", stub.LastBody<RevealBody>("POST", "/api/v1/freezes/frz_1/release").Reason, "with the reason");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "freezes_release_not_offered", "The Freezes tab offers no release to a person whom the Admiral would refuse", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Page("/api/v1/freezes/enumerate", "[{\"Id\":\"frz_1\",\"Scope\":\"Tenant\",\"Reason\":\"Bad deploy\",\"MayRelease\":false,\"CreatedUtc\":\"2026-12-01T00:00:00Z\"}]");
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/server?tab=guards", stub))
                {
                    AssertTrue(host.WaitForText("Bad deploy"), "listed\n" + host.Screen());
                    host.Press("r");
                    host.Pump();
                    AssertFalse(host.App.Modals.IsActive, "no form\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "grant_states_containment", "Giving a permission confirms with what the containment level in use protects, and the advice to wait for more", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("POST", "/api/v1/employees/emp_1/authority/preview", "{\"Lines\":[{\"Kind\":\"Dispatch\",\"WithoutAsking\":true}],\"NotCovered\":[],"
                    + "\"Containment\":{\"Level\":\"SharedAccount\",\"Protects\":\"Nothing holds against a captain that goes around Armada.\",\"Reason\":\"No Harbor.\",\"Recommendation\":\"Use a separate account first.\"}}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/", stub))
                {
                    FormModal modal = new AuthorityDialogs(host.Tui.Context).Grant("emp_1", "Scout", AuthorityKindEnum.Dispatch, true);
                    host.Pump();
                    modal.RunSubmit();
                    AssertTrue(host.WaitForText("Give this permission?"), "the confirmation\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "What protects your computer", "the level is stated");
                    TuiCase.Contains(frame, "Nothing holds against a captain", "what it protects");
                    TuiCase.Contains(frame, "Use a separate account first.", "the advice");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "authority_tab", "An employee's Authority tab lists its permissions and what they mean", () =>
            {
                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Json("GET", "/api/v1/employees/emp_1", "{\"Id\":\"emp_1\",\"Name\":\"Scout\",\"Status\":\"Active\"}");
                stub.Page("/api/v1/employees/emp_1/authority/enumerate", "[{\"Id\":\"aut_1\",\"EmployeeId\":\"emp_1\",\"Kind\":\"Dispatch\",\"Scopes\":[{\"Kind\":\"Vessel\",\"Value\":\"*\"}],\"State\":\"Active\"}]");
                stub.Json("POST", "/api/v1/employees/emp_1/authority/preview", "{\"Lines\":[{\"Kind\":\"Dispatch\",\"WithoutAsking\":true},{\"Kind\":\"Land\",\"WithoutAsking\":false}],\"NotCovered\":[\"Reading files on its own computer\"]}");
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/employees/emp_1?tab=authority", stub))
                {
                    AssertTrue(host.WaitForText("Vessel: All"), "the permission and where\n" + host.Screen());
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Start work", "in everyday words");
                    TuiCase.Contains(frame, "Without asking you", "what it may do");
                    TuiCase.Contains(frame, "Asks you first", "what it asks for");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "switch_executive", "Choosing an executive is remembered, opens its address, and names the dock", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.Stub.Page("/api/v1/executives/enumerate", "[{\"Id\":\"emp_ask\",\"Name\":\"Ask Armada\",\"IsBuiltIn\":true},{\"Id\":\"emp_rel\",\"Name\":\"Release Lead\"}]");
                using (TuiTestHost host = TuiCase.SignedIn(100, 30, "/executives", fx.Stub))
                {
                    host.Tui.Ask.Executives.Load();
                    AssertTrue(host.PumpUntil(() => host.Tui.Ask.Executives.All.Count == 2), "loaded");
                    host.Tui.Ask.Executives.Choose("emp_rel");
                    AssertEqual("emp_rel", host.Tui.Context.Prefs.Current.LastExecutiveId, "remembered");
                    AssertEqual("/executives/emp_rel", host.Tui.Ask.Executives.Route, "its address");
                    host.Tui.Context.Navigate("/missions");
                    host.Press("ctrl+j");
                    AssertTrue(host.WaitForText("Release Lead"), "the dock names it\n" + host.Screen());
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI executives, freezes and access", cases: cases);
        }

        /// <summary>
        /// A body with a reason.
        /// </summary>
        public sealed class RevealBody
        {
            /// <summary>
            /// Reason.
            /// </summary>
            public string? Reason { get; set; } = null;
        }
    }
}
