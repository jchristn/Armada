namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for employees and the organization tree (AG-1.23).
    /// </summary>
    public sealed class ClientContractEmployeeSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.Contract.Employees";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "crud", "Employees: create, read by id and name, enumerate, update, clear with null, duties, retire", CrudAsync),
                ClientContract.Case(Suite, this, "revisions", "Employee revisions: page, read, roll back", RevisionsAsync),
                ClientContract.Case(Suite, this, "tree", "Organization: whole trees by page, a subtree, refusals with their code, a successor", TreeAsync),
                ClientContract.Case(Suite, this, "preview", "Employee priority preview: stored list, unsaved list, unknown employee", PreviewAsync),
                ClientContract.Case(Suite, this, "authority", "Employee authority: grant, list, preview, revoke; approvals lent to a token", AuthorityAsync)
            };
            cases.Add(new TestCaseDescriptor(Suite, "event_declared", "employee.changed has a client constant", ct =>
            {
                AssertEqual(EmployeeChange.EventType, ArmadaEventTypes.EmployeeChanged);
                return Task.CompletedTask;
            }));
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: employees and the organization", cases: cases);
        }

        private static async Task CrudAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string name = "Head of R&D/" + ClientContract.Suffix();
            Employee manager = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Manager " + ClientContract.Suffix() }))!;
            Employee created = (await c.Employees.CreateAsync(new EmployeeCreateRequest
            {
                Name = name,
                Title = "Lead",
                ParentEmployeeId = manager.Id,
                Duties = new List<DutyEnum> { DutyEnum.Judge },
                StageBudgetMinutes = 30,
                SelectionStrategy = CaptainSelectionStrategyEnum.FirstAvailable,
                Reason = "contract"
            }))!;
            AssertStartsWith("emp_", created.Id, "id prefix");
            AssertEqual("employee.judge", created.PromptTemplateName, "template of the first duty");
            AssertEqual(manager.Id, created.ParentEmployeeId);
            AssertFalse(created.IsBuiltIn, "not built in");
            AssertEqual(name, (await c.Employees.GetAsync(created.Id))?.Name);
            AssertEqual(created.Id, (await c.Employees.GetByNameAsync(name))?.Id, "a name is escaped");
            await ClientContract.ExpectErrorAsync(() => c.Employees.GetAsync("emp_missing"), "unknown", 404, 404);
            await ClientContract.ExpectErrorAsync(() => c.Employees.CreateAsync(new EmployeeCreateRequest { Name = name }), "name taken", 409, 409);
            await ClientContract.ExpectErrorAsync(() => c.Employees.CreateAsync(new EmployeeCreateRequest()), "no name", 400, 400);

            EnumerationResult<Employee> reports = (await c.Employees.EnumerateAsync(new EmployeeEnumerateRequest { ParentEmployeeId = manager.Id, Duty = DutyEnum.Judge, Status = "Active", MaxResults = 5 }))!;
            AssertEqual(created.Id, reports.Objects.Single().Id, "filters");
            AssertEqual(5, reports.MaxResults, "page size sent");
            AssertEqual(0, (await c.Employees.EnumerateAsync(new EmployeeEnumerateRequest { ParentEmployeeId = manager.Id, Duty = DutyEnum.Build }))!.Objects.Count, "duty filter");
            AssertNotNull(await c.Employees.EnumerateAsync(), "no body");
            await ClientContract.ExpectErrorAsync(() => c.Employees.EnumerateAsync(new EmployeeEnumerateRequest { Status = "Asleep" }), "bad status", 400, 400);

            Employee kept = (await c.Employees.UpdateAsync(created.Id, new EmployeeUpdateRequest { Title = "" }))!;
            AssertNull(kept.Title, "an empty string clears");
            AssertEqual(30, kept.StageBudgetMinutes, "a null that was not marked is left out");
            AssertEqual(manager.Id, kept.ParentEmployeeId);
            Employee cleared = (await c.Employees.UpdateAsync(created.Id, new EmployeeUpdateRequest { StageBudgetMinutesPresent = true, SelectionStrategyPresent = true, ParentEmployeeIdPresent = true }))!;
            AssertNull(cleared.StageBudgetMinutes, "a marked null clears");
            AssertNull(cleared.SelectionStrategy);
            AssertNull(cleared.ParentEmployeeId, "now a root");

            EmployeeTrackRecordReport record = (await c.Employees.GetTrackRecordAsync(created.Id))!;
            AssertEqual(created.Id, record.EmployeeId);
            AssertEqual(0, record.Detection.Count, "never measured");
            AssertNull(record.Precision.Rate, "no findings yet");
            EmployeeDuties duties = (await c.Employees.GetDutiesAsync(created.Id))!;
            AssertEqual(DutyEnum.Judge, duties.Duties.Single().Duty);
            AssertEqual(StageSubmissionKindEnum.Verdict, duties.Duties.Single().OutputContract);
            AssertTrue(duties.Duties.Single().Verifies, "a judge verifies");

            Employee retired = (await c.Employees.RetireAsync(created.Id))!;
            AssertEqual(EmployeeStatusEnum.Retired, retired.Status);
            AssertEqual(EmployeeStatusEnum.Retired, (await c.Employees.GetAsync(created.Id))?.Status, "the record stays");
        }

        private static async Task AuthorityAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Holder " + ClientContract.Suffix() }))!;
            AuthorityGrantRequest request = new AuthorityGrantRequest { Kind = AuthorityKindEnum.Dispatch, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any) } };
            AuthorityItem item = (await c.Authority.GrantAsync(employee.Id, request))!;
            AssertStartsWith("aui_", item.Id, "id prefix");
            AssertEqual(item.Id, (await c.Authority.EnumerateAsync(employee.Id))!.Objects.Single().Id);
            AssertEqual(AuthorityOutcomeEnum.Allowed, (await c.Authority.PreviewAsync(employee.Id, new AuthorityPreviewRequest { Tool = "dispatch" }))!.Decision!.Outcome);
            AssertEqual(AuthorityItemStateEnum.Revoked, (await c.Authority.RevokeAsync(employee.Id, item.Id))!.State);
            await ClientContract.ExpectErrorAsync(() => c.Authority.GrantAsync(employee.Id, new AuthorityGrantRequest()), "no kind", 400, 400);

            Credential credential = (await c.Credentials.CreateHarnessAsync(new CredentialIssueRequest { Name = "lent-" + ClientContract.Suffix() }))!;
            LentApprovals lent = new LentApprovals { Approvals = new List<LentApproval> { new LentApproval { Kind = LendableApprovalEnum.Deployment } } };
            AssertEqual(LendableApprovalEnum.Deployment, (await c.Credentials.UpdateApprovalsAsync(credential.Id, lent))!.Approvals.Single().Kind);
            AssertEqual(1, (await c.Credentials.GetApprovalsAsync(credential.Id))!.Approvals.Count);
            await c.Credentials.DeleteAsync(credential.Id);
        }

        private static async Task RevisionsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Revised " + ClientContract.Suffix(), Description = "one" }))!;
            await c.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest { Description = "two", Reason = "Better", Evidence = new List<string> { "msn_1" } });
            EnumerationResult<EmployeeRevision> page = (await c.Employees.EnumerateRevisionsAsync(employee.Id, new EnumerationQuery { MaxResults = 1 }))!;
            AssertEqual(2, (int)page.TotalRecords);
            AssertEqual(2, page.Objects.Single().Number, "newest first");
            AssertEqual("Better", page.Objects.Single().Reason);
            AssertEqual("msn_1", page.Objects.Single().Evidence.Single());
            AssertEqual("one", (await c.Employees.GetRevisionAsync(employee.Id, 1))?.Definition.Description);
            await ClientContract.ExpectErrorAsync(() => c.Employees.GetRevisionAsync(employee.Id, 9), "no such revision", 404, 404);
            Employee back = (await c.Employees.RollbackAsync(employee.Id, 1, new EmployeeChangeNote { Reason = "Worse" }))!;
            AssertEqual("one", back.Description);
            AssertEqual("Worse", (await c.Employees.GetRevisionAsync(employee.Id, 3))?.Reason, "a rollback is a revision");
            await ClientContract.ExpectErrorAsync(() => c.Employees.RollbackAsync(employee.Id, 1), "already in use", 400, 400);
        }

        private static async Task TreeAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Employee root = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Root " + suffix }))!;
            Employee left = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Left " + suffix, ParentEmployeeId = root.Id }))!;
            Employee right = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Right " + suffix, ParentEmployeeId = root.Id }))!;

            OrganizationTreeNode tree = (await c.Organization.GetSubtreeAsync(root.Id))!;
            AssertEqual(left.Id + "," + right.Id, String.Join(",", tree.Reports.Select(r => r.Employee.Id)));
            EnumerationResult<OrganizationTreeNode> all = (await c.Organization.GetTreeAsync(new PagedQuery { MaxResults = 1000 }))!;
            AssertTrue(all.Objects.Any(t => t.Employee.Id == root.Id), "the root is a tree");
            AssertFalse(all.Objects.Any(t => t.Employee.Id == left.Id), "a report is not");
            EnumerationResult<OrganizationTreeNode> one = (await c.Organization.GetTreeAsync(new PagedQuery { MaxResults = 1 }))!;
            AssertEqual(1, one.Objects.Count);
            AssertEqual(all.TotalRecords, one.TotalRecords);
            await ClientContract.ExpectErrorAsync(() => c.Organization.GetSubtreeAsync("emp_missing"), "unknown", 404, 404);

            AssertEqual("Cycle", (await ClientContract.ExpectErrorAsync(() => c.Employees.UpdateAsync(root.Id, new EmployeeUpdateRequest { ParentEmployeeId = left.Id }), "cycle", 409, 409)).Code);
            AssertEqual("ManagerNotFound", (await ClientContract.ExpectErrorAsync(() => c.Employees.UpdateAsync(left.Id, new EmployeeUpdateRequest { ParentEmployeeId = "emp_missing" }), "manager", 400, 400)).Code);
            AssertEqual("SuccessorRequired", (await ClientContract.ExpectErrorAsync(() => c.Employees.RetireAsync(root.Id), "successor", 409, 409)).Code);
            await c.Employees.RetireAsync(root.Id, left.Id);
            AssertEqual(left.Id, (await c.Employees.GetAsync(right.Id))?.ParentEmployeeId, "the successor takes the team");
            AssertTrue((await c.Organization.GetTreeAsync(new PagedQuery { MaxResults = 1000 }, true))!.Objects.Any(t => t.Employee.Id == root.Id), "retired shown when asked for");
            AssertFalse((await c.Organization.GetTreeAsync(new PagedQuery { MaxResults = 1000 }))!.Objects.Any(t => t.Employee.Id == root.Id), "and left out by default");
        }

        private static async Task PreviewAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "preview");
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest
            {
                Name = "Previewed " + ClientContract.Suffix(),
                Duties = new List<DutyEnum> { DutyEnum.Judge },
                CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { CaptainId = captain.Id } }
            }))!;
            foreach (string reference in new[] { employee.Id, employee.Name })
            {
                EmployeePriorityPreview stored = (await c.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest { Employee = reference }))!;
                AssertEqual(employee.Id, stored.EmployeeId);
                AssertEqual(DutyEnum.Judge, stored.Duty, "the first duty");
                AssertFalse(stored.Unsaved, "the stored list");
                AssertEqual(1, stored.Priorities.Single().MatchCount);
            }

            EmployeePriorityPreview unsaved = (await c.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest
            {
                Duty = DutyEnum.Build,
                CaptainPriorities = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "no-such-model" }, new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode } }
            }))!;
            AssertTrue(unsaved.Unsaved, "the list sent");
            AssertNull(unsaved.EmployeeId);
            AssertEqual(0, unsaved.Priorities[0].MatchCount);
            AssertTrue(unsaved.Priorities[1].MatchCount >= 1, "the captain of that runtime");
            await ClientContract.ExpectErrorAsync(() => c.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest { Employee = "nobody" }), "unknown", 404, 404);
        }
    }
}
