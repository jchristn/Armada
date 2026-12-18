namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Organization;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Organization in the TUI against a stubbed server: the org tree (expand, collapse, retired employees, open) and the
    /// revisions of an employee (read, compare, roll back after a confirmation).
    /// </summary>
    public sealed class TuiOrganizationSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Organization";
        private const string TreePath = "/api/v1/organization/tree";
        private const string RevisionsPath = "/api/v1/employees/emp_worker/revisions/";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "tree_expands_and_collapses", "The tree shows every level, and arrows and + and - open and close it", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/organization");
                OrgTreeScreen screen = Loaded(host);
                AssertEqual("Armada,Lead,Worker", Names(screen), "open at first");
                TuiCase.Contains(host.Screen(), "Lead, Team lead", "name and title");
                TuiCase.Contains(host.Screen(), "A duty is the kind of work a stage asks for.", "says what a duty is");
                host.Press("down");
                host.Press("left");
                AssertEqual("Armada,Lead", Names(screen), "Left closes the lead");
                host.Press("left");
                AssertEqual("emp_root", screen.Tree.Current!.Employee.Id, "Left again goes to the manager");
                host.Press("-");
                AssertEqual("Armada", Names(screen), "collapse all");
                screen.Load();
                host.SettleRequests();
                AssertEqual("Armada", Names(screen), "closed stays closed after a reload");
                host.Press("+");
                AssertEqual("Armada,Lead,Worker", Names(screen), "expand all");
            }));

            cases.Add(TuiCase.Sync(Suite, "tree_shows_retired", "x asks the server for retired employees too", () =>
            {
                StubHttpHandler stub = Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OrgTreeScreen screen = Loaded(host);
                host.Press("x");
                TuiEntityFixtures.WaitForRequest(host, stub, "GET", TreePath, r => r.Query.Contains("includeRetired=true", StringComparison.OrdinalIgnoreCase), "retired asked for");
                AssertTrue(screen.IncludeRetired, "shown");
            }));

            cases.Add(TuiCase.Sync(Suite, "tree_opens_employee", "Enter opens the employee under the cursor", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/organization");
                Loaded(host);
                host.Press("end");
                host.Press("enter");
                AssertEqual("/employees/emp_worker", host.Tui.Context.Router.Current!.FullPath, "address");
            }));

            cases.Add(TuiCase.Sync(Suite, "tree_load_error", "A failed read is said on the screen", () =>
            {
                StubHttpHandler stub = Server();
                stub.On("GET", TreePath, body => StubHttpHandler.Response(HttpStatusCode.InternalServerError, "{\"Message\":\"tree is down\"}"));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OrgTreeScreen screen = TuiEntityFixtures.Screen<OrgTreeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.LoadError != null, "error", 15000);
                TuiCase.Contains(host.Screen(), "! ", "shown");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "revisions_read_and_compare", "History lists the revisions; one is read and compared", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/employees/emp_worker?tab=history");
                EmployeeScreen screen = History(host);
                string frame = host.Screen();
                TuiCase.Contains(frame, "2 *", "the one in use is marked");
                TuiCase.Contains(frame, "Second words", "reason");
                AssertFalse(screen.VisibleActions().Contains("Roll Back"), "the one in use cannot be rolled back to");
                screen.RunAction("read-revision");
                host.SettleRequests();
                TuiCase.Contains(host.Screen(), "Second description", "the definition");
                host.Press("esc");
                screen.RunAction("compare-previous");
                AssertTrue(host.PumpUntil(() => host.Tui.Context.Modals.IsModalOpen), "diff");
                frame = host.Screen();
                TuiCase.Contains(frame, "First description", "removed");
                TuiCase.Contains(frame, "Second description", "added");
            }));

            cases.Add(TuiCase.Sync(Suite, "revisions_roll_back", "Rolling back asks first and then sends the revision", () =>
            {
                StubHttpHandler stub = Server();
                int posts = 0;
                stub.On("POST", RevisionsPath + "1/rollback", body =>
                {
                    posts++;
                    return StubHttpHandler.Response(HttpStatusCode.OK, ArmadaJson.Serialize(Worker()));
                });
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_worker?tab=history");
                EmployeeScreen screen = History(host);
                screen.Revisions.Grid.MoveCursor(1);
                AssertTrue(screen.VisibleActions().Contains("Roll Back"), "offered on the older one");
                screen.RunAction("rollback");
                host.SettleRequests();
                TuiCase.Contains(host.Screen(), "back to revision 1?", "asks");
                AssertEqual(0, posts, "nothing sent yet");
                host.Press("n");
                host.SettleRequests();
                AssertEqual(0, posts, "declined");
                screen.RunAction("rollback");
                host.SettleRequests();
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => posts == 1, "rollback sent");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI organization", cases: cases);
        }

        internal static StubHttpHandler Server()
        {
            StubHttpHandler stub = TuiEntityFixtures.Server();
            Employee root = new Employee("Armada", "employee.worker") { Id = "emp_root" };
            Employee lead = new Employee("Lead", "employee.worker") { Id = "emp_lead", Title = "Team lead", ParentEmployeeId = "emp_root" };
            OrganizationTreeNode tree = new OrganizationTreeNode(root, 0);
            OrganizationTreeNode team = new OrganizationTreeNode(lead, 1);
            team.Reports.Add(new OrganizationTreeNode(Worker(), 2));
            tree.Reports.Add(team);
            stub.Json("GET", TreePath, TuiEntityFixtures.Page(ArmadaJson.Serialize(tree)));
            stub.Json("GET", "/api/v1/employees/emp_worker", ArmadaJson.Serialize(Worker()));
            stub.Json("GET", "/api/v1/employees/emp_lead", ArmadaJson.Serialize(lead));
            string first = ArmadaJson.Serialize(Revision(1, "First"));
            string second = ArmadaJson.Serialize(Revision(2, "Second"));
            stub.Json("POST", RevisionsPath + "enumerate", TuiEntityFixtures.Page(second, first));
            stub.Json("GET", RevisionsPath + "1", first);
            stub.Json("GET", RevisionsPath + "2", second);
            stub.Page("/api/v1/trials/enumerate", "[]");
            return stub;
        }

        private static Employee Worker()
        {
            return new Employee("Worker", "employee.worker") { Id = "emp_worker", ParentEmployeeId = "emp_lead", TenantId = "ten_default", Description = "Second description", CurrentRevisionId = "erv_2" };
        }

        private static EmployeeRevision Revision(int number, string word)
        {
            return new EmployeeRevision
            {
                Id = "erv_" + number,
                EmployeeId = "emp_worker",
                Number = number,
                State = number == 2 ? EmployeeRevisionStateEnum.Active : EmployeeRevisionStateEnum.Superseded,
                Reason = word + " words",
                Definition = new EmployeeDefinition { Description = word + " description", PromptTemplateName = "employee.worker" }
            };
        }

        private static OrgTreeScreen Loaded(TuiTestHost host)
        {
            OrgTreeScreen screen = TuiEntityFixtures.Screen<OrgTreeScreen>(host);
            TuiEntityFixtures.WaitFor(host, () => screen.Tree.Current != null, "tree", 15000);
            return screen;
        }

        private static EmployeeScreen History(TuiTestHost host)
        {
            EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
            TuiEntityFixtures.WaitFor(host, () => screen.Entity != null && screen.Revisions.Grid.Rows.Count == 2, "revisions", 15000);
            AssertEqual("history", screen.ActivePanel, "?tab= opens the panel");
            return screen;
        }

        private static string Names(OrgTreeScreen screen)
        {
            return String.Join(",", screen.Tree.Rows().Select(r => r.Node.Employee.Name));
        }
    }
}
