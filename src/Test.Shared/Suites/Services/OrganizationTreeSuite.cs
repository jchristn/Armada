namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.11: cycle and depth refusal, and the questions the organization tree answers.
    /// </summary>
    public sealed class OrganizationTreeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OrganizationTree";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("trees_subtree_ancestors_root", "The trees of a tenant, a subtree, the managers above an employee and its root", TestTags.Positive, TreesSubtreeAncestorsRootAsync),
                Case("trees_are_paged", "The trees of a tenant come a page at a time, each one whole", TestTags.Positive, TreesArePagedAsync),
                Case("lowest_common_manager", "The lowest common manager for every shape: siblings, cousins, a manager and its report, two trees", TestTags.Positive, LowestCommonManagerAsync),
                Case("cycles_are_refused", "A move under itself, under a report or under a deeper employee is refused and changes nothing", TestTags.Negative, CyclesAreRefusedAsync),
                Case("depth_is_limited", "Five levels below a root are allowed by default, and a hire or a move past the limit is refused", TestTags.Negative, DepthIsLimitedAsync),
                Case("direct_reports_are_bounded", "A manager at the limit of direct reports takes no hire, no move and no team, and retired employees do not count", TestTags.Negative, DirectReportsAreBoundedAsync),
                Case("callers_see_their_part", "A caller sees the employees it may see, and one whose manager is hidden stands at the top", TestTags.Negative, CallersSeeTheirPartAsync),
                Case("administrator_sees_no_system_staff", "An administrator of the whole server sees each tenant's employees, and the API key's own only as the API key", TestTags.Positive, AdministratorSeesNoSystemStaffAsync),
                Case("retire_moves_the_team", "Retiring keeps the record and moves the team to the manager or to a successor", TestTags.Positive, RetireMovesTheTeamAsync),
                Case("concurrent_moves_make_no_cycle", "Two moves that would make a cycle together never both succeed", TestTags.Reliability, ConcurrentMovesMakeNoCycleAsync),
                Case("concurrent_hires_and_retire", "Employees hired while their manager retires end up under a manager that still works, or are refused", TestTags.Reliability, ConcurrentHiresAndRetireAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Organization tree (AG-1.11)", cases);
        }

        private static async Task TreesSubtreeAncestorsRootAsync(EmployeeFixture fx)
        {
            Employee vp = await fx.HireAsync(fx.AdminA, "VP");
            Employee director = await fx.HireAsync(fx.AdminA, "Director", vp);
            Employee judge = await fx.HireAsync(fx.AdminA, "Judge", director);
            Employee builder = await fx.HireAsync(fx.AdminA, "Builder", director);
            await fx.HireAsync(fx.AdminA, "Ask", null);
            await fx.HireAsync(fx.AdminB, "Elsewhere", null);

            AssertEqual("Ask;VP(Director(Builder;Judge))", Show((await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA)).Objects));
            AssertEqual("Ask;VP(Director(Builder;Judge))", Show((await fx.Tree.ReadTreesAsync(fx.AdminA)).Objects));
            AssertEqual("Elsewhere", Show((await fx.Tree.ReadTreesAsync(fx.AdminB)).Objects));
            OrganizationTreeNode subtree = (await fx.Tree.ReadSubtreeAsync(EmployeeFixture.TenantA, director.Id))!;
            AssertEqual("Director(Builder;Judge)", Show(new List<OrganizationTreeNode> { subtree }));
            AssertEqual(1, subtree.Reports[0].Depth, "depth counts from the top of what was asked for");
            AssertEqual("Director,VP", String.Join(",", (await fx.Tree.ReadAncestorsAsync(EmployeeFixture.TenantA, builder.Id)).Select(e => e.Name)));
            AssertEqual(0, (await fx.Tree.ReadAncestorsAsync(EmployeeFixture.TenantA, vp.Id)).Count, "a root has no manager");
            AssertEqual(vp.Id, (await fx.Tree.ReadRootAsync(EmployeeFixture.TenantA, judge.Id))?.Id);
            AssertEqual(vp.Id, (await fx.Tree.ReadRootAsync(EmployeeFixture.TenantA, vp.Id))?.Id, "a root is its own root");
            AssertNull(await fx.Tree.ReadRootAsync(EmployeeFixture.TenantB, judge.Id), "another tenant");
            AssertNull(await fx.Tree.ReadSubtreeAsync(fx.AdminB, director.Id), "another tenant's caller");
        }

        private static async Task AdministratorSeesNoSystemStaffAsync(EmployeeFixture fx)
        {
            await fx.HireAsync(fx.AdminA, "Here");
            await fx.HireAsync(fx.AdminB, "There");
            AuthContext key = AuthContext.Authenticated(Constants.SystemTenantId, Constants.SystemUserId, true, true, "Test");
            await fx.HireAsync(key, "Key staff");
            AuthContext admin = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.AdminA.UserId!, true, true, "Test");

            AssertEqual("Here;There", Show((await fx.Tree.ReadTreesAsync(admin)).Objects));
            AssertEqual("Here;Key staff;There", Show((await fx.Tree.ReadTreesAsync(key)).Objects));
            EnumerationResult<Employee> listed = await fx.Employees.EnumerateAsync(admin, new EnumerationQuery { MaxResults = 10 });
            AssertEqual("Here,There", String.Join(",", listed.Objects.Select(e => e.Name).OrderBy(n => n, StringComparer.Ordinal)));
            AssertEqual(2, (int)listed.TotalRecords, "the count leaves them out too");
        }

        private static async Task TreesArePagedAsync(EmployeeFixture fx)
        {
            Employee a = await fx.HireAsync(fx.AdminA, "A");
            await fx.HireAsync(fx.AdminA, "A report", a);
            await fx.HireAsync(fx.AdminA, "C");
            await fx.HireAsync(fx.AdminA, "B");
            EnumerationResult<OrganizationTreeNode> first = await fx.Tree.ReadTreesAsync(fx.AdminA, false, new EnumerationQuery { MaxResults = 2 });
            AssertEqual("A(A report);B", Show(first.Objects));
            AssertEqual(3, (int)first.TotalRecords, "trees and not employees are counted");
            AssertEqual("C", Show((await fx.Tree.ReadTreesAsync(fx.AdminA, false, new EnumerationQuery { MaxResults = 2, Skip = 2 })).Objects));
            AssertEqual(OrganizationTreeService.DefaultPageSize, (await fx.Tree.ReadTreesAsync(fx.AdminA)).MaxResults, "default page");
        }

        private static async Task LowestCommonManagerAsync(EmployeeFixture fx)
        {
            Employee vp = await fx.HireAsync(fx.AdminA, "VP");
            Employee left = await fx.HireAsync(fx.AdminA, "Left", vp);
            Employee right = await fx.HireAsync(fx.AdminA, "Right", vp);
            Employee leftA = await fx.HireAsync(fx.AdminA, "Left A", left);
            Employee leftB = await fx.HireAsync(fx.AdminA, "Left B", left);
            Employee rightA = await fx.HireAsync(fx.AdminA, "Right A", right);
            Employee other = await fx.HireAsync(fx.AdminA, "Other");
            AssertEqual("Left", await CommonAsync(fx, leftA, leftB), "siblings");
            AssertEqual("VP", await CommonAsync(fx, leftA, rightA), "cousins");
            AssertEqual("VP", await CommonAsync(fx, leftA, right), "an uncle");
            AssertEqual("VP", await CommonAsync(fx, left, leftA), "a manager does not decide its own dispute");
            AssertEqual("Left", await CommonAsync(fx, leftA, leftA), "one employee twice");
            AssertNull(await CommonAsync(fx, vp, leftA), "nobody stands above a root");
            AssertNull(await CommonAsync(fx, leftA, other), "two trees");
        }

        private static async Task CyclesAreRefusedAsync(EmployeeFixture fx)
        {
            Employee a = await fx.HireAsync(fx.AdminA, "A");
            Employee b = await fx.HireAsync(fx.AdminA, "B", a);
            Employee c = await fx.HireAsync(fx.AdminA, "C", b);
            foreach (Employee manager in new[] { a, b, c })
            {
                EmployeeWriteResult result = await MoveAsync(fx, a, manager.Id);
                AssertEqual(EmployeeWriteStatusEnum.TreeRefused, result.Status);
                AssertEqual(OrganizationTreeRefusalEnum.Cycle, result.TreeRefusal);
            }

            AssertEqual("A(B(C))", Show((await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA)).Objects));
            AssertEqual(OrganizationTreeRefusalEnum.ManagerNotFound, (await MoveAsync(fx, a, "emp_none")).TreeRefusal);
            Employee foreign = await fx.HireAsync(fx.AdminB, "Foreign");
            AssertEqual(OrganizationTreeRefusalEnum.ManagerNotFound, (await MoveAsync(fx, a, foreign.Id)).TreeRefusal, "a manager of another tenant");
            AuthContext global = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.AdminA.UserId!, true, true, "Test");
            AssertEqual(OrganizationTreeRefusalEnum.ManagerNotFound, (await fx.Employees.UpdateAsync(global, a.Id, new EmployeeUpdateRequest { ParentEmployeeId = foreign.Id })).TreeRefusal, "also for a global admin");
        }

        private static async Task DepthIsLimitedAsync(EmployeeFixture fx)
        {
            Employee root = await fx.HireAsync(fx.AdminA, "L0");
            Employee last = root;
            for (int level = 1; level <= 5; level++) last = await fx.HireAsync(fx.AdminA, "L" + level, last);
            EmployeeWriteResult hire = await fx.Employees.CreateAsync(fx.AdminA, new Employee("L6", "employee.worker") { ParentEmployeeId = last.Id });
            AssertEqual(OrganizationTreeRefusalEnum.TooDeep, hire.TreeRefusal, "a hire at level 6");
            AssertNull(await fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "L6"), "nothing was stored");
            Employee top = await fx.HireAsync(fx.AdminA, "Top");
            AssertEqual(OrganizationTreeRefusalEnum.TooDeep, (await MoveAsync(fx, root, top.Id)).TreeRefusal, "a move counts the levels below the one that moves");
            fx.Tree.MaxDepth = 6;
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await MoveAsync(fx, root, top.Id)).Status, "a higher limit");
            fx.Tree.MaxDepth = 1;
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Employees.UpdateAsync(fx.AdminA, last.Id, new EmployeeUpdateRequest { Title = "Deep" })).Status, "a lower limit blocks no other change");
            fx.Tree.MaxDepth = null;
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Employees.CreateAsync(fx.AdminA, new Employee("L6", "employee.worker") { ParentEmployeeId = last.Id })).Status, "no limit");
            AssertThrows<ArgumentOutOfRangeException>(() => fx.Tree.MaxDepth = 0);
        }

        private static async Task DirectReportsAreBoundedAsync(EmployeeFixture fx)
        {
            Employee root = await fx.HireAsync(fx.AdminA, "Root");
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead", root);
            await fx.HireAsync(fx.AdminA, "One", lead);
            await fx.HireAsync(fx.AdminA, "Two", lead);
            Employee last = lead;
            for (int i = 1; i < CollectionLimits.MaxDirectReports; i++) last = await fx.HireAsync(fx.AdminA, "Report " + i, root);

            EmployeeWriteResult hire = await fx.Employees.CreateAsync(fx.AdminA, new Employee("Extra", "employee.worker") { ParentEmployeeId = root.Id });
            AssertEqual(OrganizationTreeRefusalEnum.TooManyReports, hire.TreeRefusal, "a hire");
            Employee other = await fx.HireAsync(fx.AdminA, "Other");
            AssertEqual(OrganizationTreeRefusalEnum.TooManyReports, (await MoveAsync(fx, other, root.Id)).TreeRefusal, "a move");
            AssertEqual(OrganizationTreeRefusalEnum.TooManyReports, (await fx.Employees.RetireAsync(fx.AdminA, lead.Id)).TreeRefusal, "a team of two for one place");

            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Employees.RetireAsync(fx.AdminA, last.Id)).Status);
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await MoveAsync(fx, other, root.Id)).Status, "a retired employee leaves room");
            AssertEqual(CollectionLimits.MaxDirectReports, (await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA)).Objects.Single().Reports.Count);
            await AssertThrowsAsync<CollectionLimitExceededException>(() => fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA, true));
        }

        private static async Task CallersSeeTheirPartAsync(EmployeeFixture fx)
        {
            Employee hidden = await fx.HireAsync(fx.OtherA, "Hidden");
            Employee wide = await fx.HireAsync(fx.AdminA, "Wide");
            await MoveAsync(fx, wide, hidden.Id);
            await fx.HireAsync(fx.UserA, "Mine", wide);
            AssertEqual("Wide(Mine)", Show((await fx.Tree.ReadTreesAsync(fx.UserA)).Objects));
            AssertEqual("Hidden(Wide)", Show((await fx.Tree.ReadTreesAsync(fx.OtherA)).Objects));
            AssertNull(await fx.Tree.ReadSubtreeAsync(fx.UserA, hidden.Id));
            AssertEqual("Wide(Mine)", Show(new List<OrganizationTreeNode> { (await fx.Tree.ReadSubtreeAsync(fx.UserA, wide.Id))! }));
            EmployeeWriteResult result = await fx.Employees.CreateAsync(fx.UserA, new Employee("Probe", "employee.worker") { ParentEmployeeId = hidden.Id });
            AssertEqual(OrganizationTreeRefusalEnum.ManagerNotFound, result.TreeRefusal, "a hidden manager reads as missing");
        }

        private static async Task RetireMovesTheTeamAsync(EmployeeFixture fx)
        {
            Employee root = await fx.HireAsync(fx.AdminA, "Root");
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead", root);
            Employee one = await fx.HireAsync(fx.AdminA, "One", lead);
            Employee two = await fx.HireAsync(fx.AdminA, "Two", lead);
            Employee deep = await fx.HireAsync(fx.AdminA, "Deep", one);

            AssertEqual(OrganizationTreeRefusalEnum.SuccessorRequired, (await fx.Employees.RetireAsync(fx.AdminA, root.Id)).TreeRefusal, "a root with a team and no successor");
            AssertEqual(OrganizationTreeRefusalEnum.Cycle, (await fx.Employees.RetireAsync(fx.AdminA, root.Id, deep.Id)).TreeRefusal, "a successor further down");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Employees.RetireAsync(fx.AdminA, lead.Id)).Status);
            AssertEqual("Root(One(Deep);Two)", Show((await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA)).Objects), "the team moves to the manager");
            AssertEqual("Root(Lead;One(Deep);Two)", Show((await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA, true)).Objects), "the record stays");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Employees.RetireAsync(fx.AdminA, root.Id, one.Id)).Status);
            AssertEqual("One(Deep;Two)", Show((await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA)).Objects), "a direct report takes the place");
            AssertEqual(fx.AdminA.UserId, (await fx.Db.Employees.ReadAsync(one.Id))!.OwnerUserId, "and the owner");

            AssertEqual(EmployeeStatusEnum.Retired, (await fx.Db.Employees.ReadAsync(lead.Id))!.Status);
            AssertEqual(1L, (await fx.Employees.EnumerateRevisionsAsync(fx.AdminA, lead.Id, new EnumerationQuery()))!.TotalRecords, "its revisions stay");
            AssertEqual(EmployeeWriteStatusEnum.Invalid, (await fx.Employees.UpdateAsync(fx.AdminA, lead.Id, new EmployeeUpdateRequest { Title = "x" })).Status, "a retired employee does not change");
            AssertEqual(OrganizationTreeRefusalEnum.ManagerRetired, (await MoveAsync(fx, two, lead.Id)).TreeRefusal, "and manages no one");
            await AssertThrowsAsync<DuplicateEntityException>(() => fx.HireAsync(fx.AdminA, "Lead"));
        }

        private static async Task ConcurrentMovesMakeNoCycleAsync(EmployeeFixture fx)
        {
            for (int round = 0; round < 10; round++)
            {
                Employee a = await fx.HireAsync(fx.AdminA, "A" + round);
                Employee b = await fx.HireAsync(fx.AdminA, "B" + round);
                EmployeeWriteResult[] results = await Task.WhenAll(Task.Run(() => MoveAsync(fx, a, b.Id)), Task.Run(() => MoveAsync(fx, b, a.Id)));
                AssertEqual(1, results.Count(r => r.Status == EmployeeWriteStatusEnum.Ok), "one move of round " + round);
                AssertEqual(OrganizationTreeRefusalEnum.Cycle, results.Single(r => r.Status != EmployeeWriteStatusEnum.Ok).TreeRefusal);
            }
        }

        private static async Task ConcurrentHiresAndRetireAsync(EmployeeFixture fx)
        {
            Employee root = await fx.HireAsync(fx.AdminA, "Root");
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead", root);
            Task<EmployeeWriteResult> retire = Task.Run(() => fx.Employees.RetireAsync(fx.AdminA, lead.Id));
            EmployeeWriteResult[] hires = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(() =>
                fx.Employees.CreateAsync(fx.AdminA, new Employee("Hire " + i, "employee.worker") { ParentEmployeeId = lead.Id }))));
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await retire).Status);
            AssertTrue(hires.All(h => h.Status == EmployeeWriteStatusEnum.Ok || h.TreeRefusal == OrganizationTreeRefusalEnum.ManagerRetired), "each hire is made or refused");
            OrganizationTreeNode tree = (await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA)).Objects.Single();
            AssertEqual(hires.Count(h => h.Status == EmployeeWriteStatusEnum.Ok), tree.Reports.Count, "nobody is left under the retired lead");
        }

        private static Task<EmployeeWriteResult> MoveAsync(EmployeeFixture fx, Employee employee, string managerId)
        {
            return fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { ParentEmployeeId = managerId });
        }

        private static async Task<string?> CommonAsync(EmployeeFixture fx, Employee first, Employee second)
        {
            Employee? forward = await fx.Tree.ReadLowestCommonManagerAsync(EmployeeFixture.TenantA, first.Id, second.Id);
            Employee? backward = await fx.Tree.ReadLowestCommonManagerAsync(EmployeeFixture.TenantA, second.Id, first.Id);
            AssertEqual(forward?.Id, backward?.Id, "the order of the two means nothing");
            return forward?.Name;
        }

        private static string Show(List<OrganizationTreeNode> nodes)
        {
            return String.Join(";", nodes.Select(n => n.Employee.Name + (n.Reports.Count == 0 ? "" : "(" + Show(n.Reports) + ")")));
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EmployeeFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
