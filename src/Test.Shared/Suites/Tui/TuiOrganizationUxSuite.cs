namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Approvals;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// UX pass of the organization screens (AG-3.31) at 80x24 and 120x40, with names, titles and reasons as long as people
    /// write them. Each frame is written to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class TuiOrganizationUxSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.OrganizationUx";
        private const string Long = "Release engineering and customer escalation lead for the payments team";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                string suffix = width + "x" + height;

                cases.Add(TuiCase.Sync(Suite, "tree_" + suffix, "The org tree at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/organization", width, height);
                    OrgTreeScreen screen = TuiEntityFixtures.Screen<OrgTreeScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Tree.Current != null, "tree", 15000);
                    AssertTrue(host.PumpUntil(() => screen.Tree.Idle.Count == 1), "advice read");
                    host.Pump();
                    string tree = TuiUxCaptureSuite.Save(host, "org-tree-" + suffix);
                    TuiCase.Contains(tree, "[Frozen]  (Plan, Judge)", "a long title gives way to the status and the duties");
                    TuiCase.Contains(tree, "Worker  [Idle]  (Build)", "who has no work");
                    TuiCase.NotContains(tree, "()", "no empty duties");
                    TuiCase.NotContains(tree, "Ask Armada, ask armada", "a title that repeats the name is left out");
                    TuiCase.Contains(tree, "Lead, Team lead", "a title that says more stays");
                    host.Press("end");
                    host.PumpUntil(() => host.Screen().Contains("Hired by Lead", StringComparison.Ordinal));
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "org-tree-about-" + suffix), "Worker: Hired by Lead on", "where the selected employee came from");
                    TuiCase.Contains(host.Screen(), "No work in thirty days", "what the server advises");
                    host.Press("end").Press("m");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "move form");
                    TuiUxCaptureSuite.Save(host, "org-move-form-" + suffix);
                    host.Press("esc").Press("del");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "retire form");
                    TuiUxCaptureSuite.Save(host, "org-retire-form-" + suffix);
                    host.Press("ctrl+s");
                    host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog);
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "org-retire-confirm-" + suffix), "Mission: Fix the login (In progress)", "open work in words");
                    host.Press("esc").Press("n");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "hire form");
                    TuiUxCaptureSuite.Save(host, "org-hire-form-" + suffix);
                    host.Press("esc").Press(".");
                    host.Pump();
                    TuiUxCaptureSuite.Save(host, "org-menu-" + suffix);
                }));

                cases.Add(TuiCase.Sync(Suite, "employees_" + suffix, "The employee list and directory at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/organization?tab=employees", width, height);
                    AssertTrue(host.WaitForText("Payments Release"), "rows\n" + host.Screen());
                    string employees = TuiUxCaptureSuite.Save(host, "employees-" + suffix);
                    foreach (string column in new[] { "Title", "Status", "Duties" }) TuiCase.Contains(employees, column, "what a person looks for first");
                    // Duties and the manager fit their content before the description takes the rest.
                    TuiCase.Contains(employees, width >= 120 ? "Plan, Judge" : "Plan", "the duties of the frozen director");
                    if (width >= 120) TuiCase.Contains(employees, "Manager", "the manager column at 120 columns");
                    host.Tui.Context.Navigate("/organization?tab=directory");
                    host.WaitForText("Through Lead");
                    TuiUxCaptureSuite.Save(host, "directory-" + suffix);
                }));

                cases.Add(TuiCase.Sync(Suite, "employee_" + suffix, "An employee's tabs at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/employees/emp_worker", width, height);
                    EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Entity != null, "employee", 15000);
                    host.SettleRequests();
                    foreach (string tab in new[] { "overview", "definition", "authority", "history" })
                    {
                        screen.ShowPanel(tab);
                        host.SettleRequests();
                        TuiUxCaptureSuite.Save(host, "employee-" + tab + "-" + suffix);
                    }

                    AssertTrue(host.PumpUntil(() => !host.Screen().Contains("emp_lead", StringComparison.Ordinal)), "names, not ids\n" + host.Screen());
                    string history = TuiUxCaptureSuite.Save(host, "employee-history-" + suffix);
                    TuiCase.Contains(history, "Lead, asked", "who changed it, and for whom");
                    TuiCase.Contains(history, "Better", "a trial shows beside the revisions");
                    screen.RunAction("read-revision");
                    host.SettleRequests();
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "revision-" + suffix), "Lead, asked by admin@armada", "the person who asked");
                    host.Press("esc");
                    screen.RunAction("compare-previous");
                    host.PumpUntil(() => host.Tui.Context.Modals.IsModalOpen);
                    string diff = TuiUxCaptureSuite.Save(host, "revision-diff-" + suffix);
                    TuiCase.Contains(diff, "Reason: Stricter about missing tests", "why, above the changes");
                    TuiCase.Contains(diff, "+Reject work without tests.", "what changed fits on the first page");
                    TuiCase.NotContains(diff, "On overrun", "fields that did not change are left out");
                    host.Press("esc");
                    screen.RunAction("read-trial");
                    host.Pump();
                    TuiUxCaptureSuite.Save(host, "trial-" + suffix);
                    host.Press("esc");
                    screen.RunAction("freeze");
                    host.Pump();
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "employee-freeze-" + suffix), "everyone below it: Worker", "the employee by name");
                    host.Press("esc");
                    screen.ShowPanel("authority");
                    host.SettleRequests();
                    TuiCase.Contains(host.Screen(), "Without asking you", "what it may do comes first");
                }));

                cases.Add(TuiCase.Sync(Suite, "records_" + suffix, "Agent acts, lineages and freezes at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(Server(), "/activity?source=agent-acts", width, height);
                    host.WaitForText("Had to ask");
                    AssertTrue(host.PumpUntil(() => !host.Screen().Contains("emp_worker", StringComparison.Ordinal)), "the employee by name\n" + host.Screen());
                    AgentActsScreen acts = TuiEntityFixtures.Screen<AgentActsScreen>(host);
                    TuiUxCaptureSuite.Save(host, "agent-acts-" + suffix);
                    acts.EmployeeFilter.Value = "worker";
                    AssertEqual("emp_worker", host.Tui.Context.Names.EmployeeId(acts.EmployeeFilter.Value), "found by name");
                    host.Tui.Context.Navigate("/activity?source=lineages");
                    host.WaitForText("lin_1");
                    TuiUxCaptureSuite.Save(host, "lineages-" + suffix);
                    host.Tui.Context.Navigate("/lineages/lin_1");
                    host.WaitForText("Add tests");
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "lineage-" + suffix), "In progress", "a status in words");
                    host.Tui.Context.Navigate("/server?tab=guards");
                    host.WaitForText("bad reviews");
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "freezes-" + suffix), "One employee: Worker", "the employee by name");
                }));

                cases.Add(TuiCase.Sync(Suite, "outside_agent_waits_" + suffix, "A request at " + suffix + " names the outside agent that waits, and allowing it from now on says what that agent gains", () =>
                {
                    StubHttpHandler stub = Server();
                    Proposal proposal = new Proposal { Id = "aap_1", ToolName = "dispatch", EmployeeId = "emp_lead", SummaryText = "Dispatch the fix", ArgumentsText = "{}", StandingAllow = new StandingAllowPreview { EmployeeId = "emp_lead", EmployeeName = "Lead", Kind = AuthorityKindEnum.Dispatch, Scopes = new List<AuthorityScope> { new AuthorityScope { Kind = AuthorityScopeKindEnum.Duty, Value = "ReviewUsability" } } } };
                    stub.Page("/api/v1/inbox/enumerate", "[{\"Id\":\"inb_1\",\"Kind\":\"proposal\",\"Severity\":\"Warning\",\"Title\":\"Dispatch the fix\",\"EntityName\":\"Dispatch the fix\",\"EntityType\":\"proposal\",\"EntityId\":\"aap_1\",\"Href\":\"/inbox\"}]");
                    stub.Json("GET", "/api/v1/inbox/inb_1", ArmadaJson.Serialize(new InboxItemDetail { Id = "inb_1", Kind = "proposal", Proposal = proposal, WaitingPeerName = "Partner Co" }));
                    using TuiTestHost host = TuiCase.SignedIn(width, height, "/inbox", stub);
                    AssertTrue(host.WaitForText("Who is waiting: Partner Co, an agent from outside."), "named\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "needs-you-outside-agent-" + suffix);
                    ApprovalItem item = host.Tui.Context.Approvals.Items.Single();
                    new InboxAnswers(host.Tui.Context).AllowFromNowOn(item);
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "the confirmation\n" + host.Screen());
                    TuiCase.Contains(((FormModal)host.App.Modals.Top!).Intro, "What you allow here, Partner Co can have it do from now on too", "what the outside agent gains");
                    string intro = ((FormModal)host.App.Modals.Top!).Intro;
                    TuiCase.Contains(intro, "Duty: Review usability", "the duty by its name, as the dashboard says it");
                    TuiCase.NotContains(intro, "ReviewUsability", "not the code");
                    TuiCase.Contains(intro, "on the page of Lead, under Permissions", "the dashboard's word for where to take it back");
                }));

                cases.Add(TuiCase.Sync(Suite, "out_of_scope_place_" + suffix, "A request at " + suffix + " names the place its permission does not reach by the name the server sent", () =>
                {
                    StubHttpHandler stub = Server();
                    Proposal proposal = new Proposal
                    {
                        Id = "aap_1", ToolName = "dispatch", EmployeeId = "emp_lead", SummaryText = "Dispatch the fix", ArgumentsText = "{}", Reason = AuthorityReasonEnum.OutOfScope, MissingKind = AuthorityKindEnum.Dispatch,
                        MissingPlace = new List<AuthorityPlace> { new AuthorityPlace { Kind = AuthorityScopeKindEnum.Vessel, Value = "vsl_1", Name = "storefront" } },
                        StandingAllow = new StandingAllowPreview { EmployeeId = "emp_lead", EmployeeName = "Lead", Kind = AuthorityKindEnum.Dispatch, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, "vsl_1") } }
                    };
                    stub.Page("/api/v1/inbox/enumerate", "[{\"Id\":\"inb_1\",\"Kind\":\"proposal\",\"Severity\":\"Warning\",\"Title\":\"Dispatch the fix\",\"EntityName\":\"Dispatch the fix\",\"EntityType\":\"proposal\",\"EntityId\":\"aap_1\",\"Href\":\"/inbox\"}]");
                    stub.Json("GET", "/api/v1/inbox/inb_1", ArmadaJson.Serialize(new InboxItemDetail { Id = "inb_1", Kind = "proposal", Proposal = proposal }));
                    using TuiTestHost host = TuiCase.SignedIn(width, height, "/inbox", stub);
                    AssertTrue(host.WaitForText("Who asks: Lead"), "the card\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "needs-you-out-of-scope-" + suffix);
                    ApprovalItem item = host.Tui.Context.Approvals.Items.Single();
                    TuiCase.Contains(String.Join("\n", ProposalText.Lines(host.Tui.Context, item.Proposal!)), "Missing permission: Its permission \"Start work\" does not reach Vessel: storefront.", "the place by its name");
                    new InboxAnswers(host.Tui.Context).AllowFromNowOn(item);
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "the confirmation\n" + host.Screen());
                    string intro = ((FormModal)host.App.Modals.Top!).Intro;
                    TuiCase.Contains(intro, "Vessel: storefront", "where it may from now on, by its name");
                    TuiCase.NotContains(intro, "vsl_1", "not the id");

                    proposal.MissingPlace![0].Name = null;
                    TuiCase.NotContains(String.Join("\n", ProposalText.Lines(host.Tui.Context, proposal)), "vsl_1", "a place with no name is never a bare id");
                }));

                cases.Add(TuiCase.Sync(Suite, "needs_you_row_" + suffix, "A proposal's row in Needs You at " + suffix + " says who asks, and a button that does not fit becomes a whole +N", () =>
                {
                    StubHttpHandler stub = Server();
                    Proposal proposal = new Proposal { Id = "aap_1", ToolName = "hire_employee", EmployeeId = "emp_lead", SummaryText = "Hire Scribe", ArgumentsText = "{}" };
                    stub.Page("/api/v1/inbox/enumerate", "[{\"Id\":\"inb_1\",\"Kind\":\"proposal\",\"Severity\":\"Warning\",\"Title\":\"Waiting for your approval: Hire Scribe\",\"Detail\":\"An executive proposed an action in a conversation and is waiting for you to approve or deny it.\",\"EntityName\":\"Hire Scribe\",\"EntityType\":\"proposal\",\"EntityId\":\"aap_1\",\"EmployeeId\":\"emp_lead\",\"Href\":\"/inbox\"}]");
                    stub.Json("GET", "/api/v1/inbox/inb_1", ArmadaJson.Serialize(new InboxItemDetail { Id = "inb_1", Kind = "proposal", Proposal = proposal }));
                    using TuiTestHost host = TuiCase.SignedIn(width, height, "/inbox", stub);
                    AssertTrue(host.WaitForText("Who asks: Lead"), "who asks, on the row\n" + host.Screen());
                    string row = host.Screen().Split('\n').First(line => line.Contains("Who asks: Lead", StringComparison.Ordinal));
                    TuiUxCaptureSuite.Save(host, "needs-you-proposal-row-" + suffix);
                    TuiCase.Contains(row, "[Approve] a", "the first button stays");
                    TuiCase.NotContains(row, "An executive proposed", "not the general sentence");
                    AssertTrue(System.Text.RegularExpressions.Regex.IsMatch(row, @"(\+\d+|\] A)\s*\S?\s*$"), "the row ends with a whole button or a whole +N\n" + row);
                }));

                cases.Add(TuiCase.Sync(Suite, "hire_request_" + suffix, "A hire request at " + suffix + " says who would be hired, and can be changed before it is approved", () =>
                {
                    StubHttpHandler stub = Server();
                    HireRequest hire = new HireRequest { Name = "Scribe", Title = "Technical writer", ParentEmployeeId = "emp_lead", Duties = new List<DutyEnum> { DutyEnum.Record }, Instructions = "Write the release notes." };
                    Proposal proposal = new Proposal { Id = "aap_1", ToolName = "hire_employee", EmployeeId = "emp_lead", SummaryText = "Hire Scribe", ReasonText = "The notes are always late.", ArgumentsText = ArmadaJson.Serialize(hire) };
                    stub.Page("/api/v1/inbox/enumerate", "[{\"Id\":\"inb_1\",\"Kind\":\"proposal\",\"Severity\":\"Warning\",\"Title\":\"Hire Scribe\",\"EntityName\":\"Hire Scribe\",\"EntityType\":\"proposal\",\"EntityId\":\"aap_1\",\"Href\":\"/inbox\"}]");
                    stub.Json("GET", "/api/v1/inbox/inb_1", ArmadaJson.Serialize(new InboxItemDetail { Id = "inb_1", Kind = "proposal", Proposal = proposal }));
                    stub.Json("GET", "/api/v1/hire-requests/aap_1", ArmadaJson.Serialize(new HireRequestRecord { Id = "aap_1", Summary = "Hire Scribe", Hire = hire }));
                    stub.Json("POST", "/api/v1/hire-requests/aap_1/approve", ArmadaJson.Serialize(new HireRequestRecord { Id = "aap_1", Hire = hire }));
                    using TuiTestHost host = TuiCase.SignedIn(width, height, "/inbox", stub);
                    AssertTrue(host.WaitForText("Who would be hired: Scribe, Technical writer"), "in words\n" + host.Screen());
                    host.PumpUntil(() => host.Screen().Contains("Reports to: Lead", StringComparison.Ordinal));
                    string frame = TuiUxCaptureSuite.Save(host, "needs-you-hire-" + suffix);
                    TuiCase.Contains(frame, "Who asks: Lead", "who asks");
                    TuiCase.Contains(frame, "Reports to: Lead", "under whom");
                    TuiCase.Contains(frame, "Edit", "it can be changed");
                    host.Press("e");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "the form\n" + host.Screen());
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "hire-request-edit-" + suffix), "Nothing is hired before that.", "says what approving does");
                    FormModal form = (FormModal)host.App.Modals.Top!;
                    ((InputField)form.Form.Rows.First(row => row.Label == "Name").Field!).Value = "Chronicler";
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/hire-requests/aap_1/approve"), "nothing yet");
                    host.Press("ctrl+s");
                    TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/hire-requests/aap_1/approve") == 1, "approved");
                    HireRequest sent = stub.LastBody<HireRequestAnswer>("POST", "/api/v1/hire-requests/aap_1/approve").Hire!;
                    AssertEqual("Chronicler", sent.Name, "the change");
                    AssertEqual("Write the release notes.", sent.Instructions, "the rest as asked");
                }));
            }

            cases.Add(TuiCase.Sync(Suite, "retire_from_list", "Retire on the Employees list previews what stops and sends nothing before yes", () =>
            {
                StubHttpHandler stub = Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=employees", 100, 30);
                EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 4, "rows", 15000);
                screen.Grid.MoveCursor(3);
                AssertEqual("emp_worker", screen.Grid.Current!.Id, "on the worker");
                host.Press("del");
                RetireAfterPreview(host, stub);
            }));

            cases.Add(TuiCase.Sync(Suite, "retire_from_page", "Retire on the employee's page previews what stops and sends nothing before yes", () =>
            {
                StubHttpHandler stub = Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_worker", 100, 30);
                EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Entity != null, "employee", 15000);
                screen.RunAction("retire");
                RetireAfterPreview(host, stub);
                TuiEntityFixtures.WaitFor(host, () => host.Tui.Context.Router.Current!.Path == "/organization", "back to the list");
            }));

            cases.Add(TuiCase.Sync(Suite, "employee_label", "A name and a title, the title left out when it repeats the name, and duties fitted to a cell", () =>
            {
                AssertEqual("VP of Product", EmployeeLabel.NameAndTitle("VP of Product", " vp of product "), "the same words, any case");
                AssertEqual("Lead, Team lead", EmployeeLabel.NameAndTitle("Lead", "Team lead"), "a title that says more");
                AssertEqual("Worker", EmployeeLabel.NameAndTitle("Worker", null), "no title");
                AssertEqual(null, EmployeeLabel.JobTitle("QA Lead", "QA lead"), "nothing to show beside the name");
                List<DutyEnum> duties = new List<DutyEnum> { DutyEnum.Manage, DutyEnum.Converse };
                AssertEqual("Manage, Converse", DutyText.Fit(duties, 20, t => t), "all when they fit");
                AssertEqual("Manage +1", DutyText.Fit(duties, 12, t => t), "the first and how many more");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI organization UX pass", cases: cases);
        }

        private static void RetireAfterPreview(TuiTestHost host, StubHttpHandler stub)
        {
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "asks who takes its reports\n" + host.Screen());
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Permissions that stop with it"), "the preview\n" + host.Screen());
            TuiCase.Contains(host.Screen(), "Fix the login", "open work");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/employees/emp_worker/retire"), "nothing yet");
            host.Press("y");
            TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/employees/emp_worker/retire") == 1, "retired");
        }

        private static StubHttpHandler Server()
        {
            StubHttpHandler stub = TuiOrganizationSuite.Server();
            Employee root = new Employee("Ask Armada", "employee.worker") { Id = "emp_root", IsBuiltIn = true, Title = "ask armada" };
            Employee lead = new Employee("Lead", "employee.worker") { Id = "emp_lead", Title = "Team lead", ParentEmployeeId = "emp_root" };
            Employee frozen = new Employee("Payments Release Director", "employee.worker") { Id = "emp_frozen", Title = Long, ParentEmployeeId = "emp_lead", Status = EmployeeStatusEnum.Frozen, Duties = new List<DutyEnum> { DutyEnum.Plan, DutyEnum.Judge } };
            Employee worker = new Employee("Worker", "employee.worker") { Id = "emp_worker", ParentEmployeeId = "emp_lead", TenantId = "ten_default", Description = "Second description", CurrentRevisionId = "erv_2", CreatedByEmployeeId = "emp_lead", Duties = new List<DutyEnum> { DutyEnum.Build } };
            OrganizationTreeNode tree = new OrganizationTreeNode(root, 0);
            OrganizationTreeNode team = new OrganizationTreeNode(lead, 1);
            team.Reports.Add(new OrganizationTreeNode(frozen, 2));
            team.Reports.Add(new OrganizationTreeNode(worker, 2));
            tree.Reports.Add(team);
            stub.Json("GET", "/api/v1/organization/tree", TuiEntityFixtures.Page(ArmadaJson.Serialize(tree)));
            string all = "[" + String.Join(",", new[] { root, lead, frozen, worker }.Select(e => ArmadaJson.Serialize(e))) + "]";
            stub.Page("/api/v1/employees/enumerate", all);
            stub.Json("GET", "/api/v1/organization/advice", TuiEntityFixtures.Page(ArmadaJson.Serialize(new OrganizationAdvice { Kind = OrganizationAdviceKindEnum.Idle, EmployeeId = "emp_worker", EmployeeName = "Worker" })));
            RetirePreview preview = new RetirePreview { EmployeeId = "emp_worker", EmployeeName = "Worker", SuccessorId = "emp_lead", SuccessorName = "Lead" };
            preview.DirectReports.Add(new OrganizationMember { Id = "emp_x", Name = "Tester", Title = "QA" });
            preview.OpenWork.Add(new OpenWorkItem { Kind = "Mission", Id = "msn_1", Title = "Fix the login", Status = "InProgress" });
            preview.Authority.Add(new AuthorityChange { ItemId = "aut_1", EmployeeId = "emp_worker", EmployeeName = "Worker", Kind = AuthorityKindEnum.Dispatch, Reason = "" });
            stub.Json("POST", "/api/v1/employees/emp_worker/retire/preview", ArmadaJson.Serialize(preview));
            stub.Json("POST", "/api/v1/employees/emp_worker/retire", "{\"Kind\":\"Retire\"}");
            DirectoryEntry entry = new DirectoryEntry { EmployeeId = "emp_worker", Name = "Worker", Title = Long, ManagerName = "Lead", Reach = new DirectoryReach { Text = "Through Lead, its manager" } };
            entry.Duties.Add(DutyEnum.Judge);
            entry.Skills.Add("csharp");
            stub.Json("GET", "/api/v1/directory", TuiEntityFixtures.Page(ArmadaJson.Serialize(entry)));
            EmployeeRevision second = Revision(2, "Stricter about missing tests, because three reviews in a row let untested code through");
            second.AuthorEmployeeId = "emp_lead";
            second.DirectedByUserId = "usr_admin";
            second.Origin = EmployeeRevisionOriginEnum.PersonDirected;
            second.Evidence = new List<string> { "msn_1", "msn_2" };
            string first = ArmadaJson.Serialize(Revision(1, "First"));
            stub.Json("POST", "/api/v1/employees/emp_worker/revisions/enumerate", TuiEntityFixtures.Page(ArmadaJson.Serialize(second), first));
            stub.Json("GET", "/api/v1/employees/emp_worker/revisions/1", first);
            stub.Json("GET", "/api/v1/employees/emp_worker", ArmadaJson.Serialize(worker));
            RetuneTrial trial = new RetuneTrial { Id = "trl_1", EmployeeId = "emp_worker", State = RetuneTrialStateEnum.Finished, Outcome = RetuneTrialOutcomeEnum.Better, RevisionNumber = 2, CandidateRuns = 10, CandidatePassed = 8, BaselineRuns = 10, BaselinePassed = 5, Summary = "The new revision passed 8 of 10 reviews; the one before it passed 5 of 10." };
            stub.Page("/api/v1/trials/enumerate", "[" + ArmadaJson.Serialize(trial) + "]");
            stub.Page("/api/v1/employees/emp_worker/authority/enumerate", "[{\"Id\":\"aut_1\",\"EmployeeId\":\"emp_worker\",\"Kind\":\"Dispatch\",\"Scopes\":[{\"Kind\":\"Vessel\",\"Value\":\"*\"}],\"State\":\"Active\",\"GrantedByUserId\":\"usr_admin\",\"GrantedByEmployeeId\":\"emp_lead\"}]");
            stub.Json("POST", "/api/v1/employees/emp_worker/authority/preview", "{\"Lines\":[{\"Kind\":\"Dispatch\",\"WithoutAsking\":true},{\"Kind\":\"Land\",\"WithoutAsking\":false,\"CanBeGranted\":true}],\"NotCovered\":[\"Reading files on its own computer\"]}");
            stub.Page("/api/v1/audit/agents/enumerate", "[{\"Id\":\"act_1\",\"EmployeeId\":\"emp_worker\",\"Tool\":\"dispatch\",\"Decision\":\"NeedsApproval\",\"Result\":\"NotPerformed\",\"AuthorityItemId\":\"aut_1\",\"CreatedUtc\":\"2026-12-01T00:00:00Z\"}]");
            stub.Page("/api/v1/lineages/enumerate", "[{\"Id\":\"lin_1\",\"State\":\"Open\",\"RootKind\":\"Person\",\"MissionCount\":2,\"TurnCount\":5,\"LastActivityUtc\":\"2026-12-01T00:00:00Z\"}]");
            stub.Json("GET", "/api/v1/lineages/lin_1", "{\"Lineage\":{\"Id\":\"lin_1\",\"State\":\"Open\",\"RootKind\":\"Person\",\"RootEmployeeId\":\"emp_worker\"},\"RootTotals\":{\"Missions\":2,\"Turns\":5,\"HighestHop\":1},"
                + "\"Missions\":[{\"Id\":\"msn_1\",\"Title\":\"Add tests\",\"Status\":\"InProgress\"}],\"GuardEvents\":[{\"Id\":\"gev_1\",\"Detail\":\"Lineage work limit reached\"}]}");
            stub.Page("/api/v1/freezes/enumerate", "[{\"Id\":\"frz_1\",\"Scope\":\"Employee\",\"ScopeId\":\"emp_worker\",\"Reason\":\"bad reviews\",\"PlacedBy\":\"Person\",\"CreatedUtc\":\"2026-12-01T00:00:00Z\"}]");
            return stub;
        }

        private static EmployeeRevision Revision(int number, string reason)
        {
            return new EmployeeRevision
            {
                Id = "erv_" + number,
                EmployeeId = "emp_worker",
                Number = number,
                State = number == 2 ? EmployeeRevisionStateEnum.Active : EmployeeRevisionStateEnum.Superseded,
                Reason = reason,
                Definition = new EmployeeDefinition { Description = reason, PromptTemplateName = "employee.worker", PromptTemplateContent = "You build.\nRun the tests.\n" + (number == 2 ? "Reject work without tests.\n" : "") + "Report." }
            };
        }
    }
}
