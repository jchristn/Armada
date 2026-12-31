namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Organization;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A tenant with the built-in organization of before moves into the company structure in place, once a person says so:
    /// ids, limits and history stay, old names keep finding the employee, and every duty still has its employee. Runs on the
    /// configured provider.
    /// </summary>
    public sealed class CompanyReorganizationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.CompanyReorganization";
        private const string _Tenant = EmployeeFixture.TenantA;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("asked_once", "A tenant with the earlier organization gets one Needs You item that lists the changes, and a restart changes nothing and asks no second time", TestTags.Positive, AskedOnceAsync),
                Case("applied_in_place", "Applying renames and moves the built-in employees with their ids, limits and history, adds the managers and leaves nothing to do", TestTags.Positive, AppliedAsync),
                Case("duties_and_old_names", "Afterwards every duty, old stage name and old employee name finds the same employee", TestTags.Positive, NamesAsync),
                Case("declined", "A declined item is never raised again and a person can still apply it", TestTags.Negative, DeclinedAsync),
                Case("failed_is_no_answer", "An approval that failed or an item that lapsed is raised again; one that was carried out is not", TestTags.Negative, FailedAsync),
                Case("own_choices", "A built-in employee a person renamed keeps its name and is placed, a taken name is not taken over, and custom employees stay", TestTags.Negative, OwnChoicesAsync),
                Case("retired_member", "A retired built-in employee stays retired and is not added again", TestTags.Negative, RetiredAsync),
                Case("freezes", "A freeze on the tenant refuses it, and an employee under its own freeze keeps its name and place", TestTags.Negative, FreezesAsync),
                Case("persons_only", "A token may preview and may not apply", TestTags.Negative, PersonsOnlyAsync),
                Case("new_tenant_not_asked", "A tenant seeded with the company structure is not asked", TestTags.Negative, NewTenantAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Reorganization into the company structure", cases);
        }

        private static async Task AskedOnceAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> before = await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            CompanyReorganizationService service = Service(fx);
            Proposal asked = (await service.ProposeTenantAsync(_Tenant))!;
            AssertNotNull(asked);
            AssertEqual(ProposalStatusEnum.Pending, asked.Status);
            AssertEqual(CompanyReorganizationService.ProposalSummary, asked.SummaryText);
            AssertEqual(before["Ask Armada"].Id, asked.ExecutiveId);
            foreach (string part in new[] { "Ask Armada", "CEO", "Worker", "Software Engineer", "VP Engineering", "Engineering Manager", "VP Product", "Release Engineer", "DevOps Engineer" })
                AssertContains(part, asked.ReasonText ?? "", "the item lists the change");

            AssertNull(await service.ProposeTenantAsync(_Tenant), "asked once");
            await Seeds(fx).SeedTenantAsync(_Tenant);
            AssertNull(await Service(fx).ProposeTenantAsync(_Tenant), "asked once, after a restart");
            List<Employee> after = await AllAsync(fx);
            AssertEqual(before.Count, after.Count, "asking and restarting add nobody: " + String.Join(", ", after.Select(e => e.Name)));
            AssertTrue(after.All(e => before.TryGetValue(e.Name, out Employee? was) && was.Id == e.Id && was.ParentEmployeeId == e.ParentEmployeeId), "nor rename or move anyone");
        }

        private static async Task AppliedAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> before = await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            CompanyReorganizationService service = Service(fx);
            Proposal asked = (await service.ProposeTenantAsync(_Tenant))!;
            CompanyReorganizationPlan preview = await service.AdoptAsync(Person(fx), new CompanyReorganizationRequest { DryRun = true });
            AssertFalse(preview.Applied, "a dry run applies nothing");
            AssertEqual(before.Count, (await AllAsync(fx)).Count, "a dry run writes nothing");

            CompanyReorganizationPlan plan = await service.AdoptAsync(Person(fx), null);
            AssertTrue(plan.Applied);
            AssertEqual("", String.Join(" | ", plan.Steps.Where(s => !s.Done).Select(s => s.EmployeeName + ": " + s.Error)), "every step is done");
            AssertEqual(String.Join("|", preview.Steps.Select(s => s.Describe())), String.Join("|", plan.Steps.Select(s => s.Describe())), "it does what the preview said");

            List<Employee> after = await AllAsync(fx);
            AssertEqual(CompanyStructure.Roles.Count, after.Count, String.Join(", ", after.Select(e => e.Name)));
            foreach (CompanyRole role in CompanyStructure.Roles)
            {
                Employee holder = after.Single(e => e.Name == role.Name);
                AssertEqual(role.ManagerKey == null ? null : CompanyStructure.Find(role.ManagerKey)!.Name, after.SingleOrDefault(e => e.Id == holder.ParentEmployeeId)?.Name, "manager of " + role.Name);
                AssertEqual(role.Title, holder.Title, "title of " + role.Name);
                if (role.PreviousName == null || !before.TryGetValue(role.PreviousName, out Employee? was)) continue;
                AssertEqual(was.Id, holder.Id, role.PreviousName + " keeps its id");
                AssertEqual(was.StageBudgetMinutes, holder.StageBudgetMinutes, "and its limits");
                AssertEqual(was.PromptTemplateName, holder.PromptTemplateName, "and its prompt");
                AssertNotNull(await fx.Db.EmployeeRevisions.ReadByNumberAsync(_Tenant, holder.Id, 1), "and its history");
            }

            AssertTrue((await service.PlanAsync(_Tenant)).InPlace, "nothing is left to do");
            AssertEqual(ProposalStatusEnum.Stale, (await fx.Db.Proposals.ReadAsync(_Tenant, asked.Id))!.Status, "the open item is closed");
            AssertEqual(1, await Seeds(fx).SeedTenantAsync(_Tenant), "the Technical Writer gets its second duty");
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(_Tenant), "a restart changes nothing");
        }

        private static async Task NamesAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> before = await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            await Service(fx).AdoptAsync(Person(fx), null);
            StageEmployeeResolver resolver = new StageEmployeeResolver(fx.Db);
            foreach (DutyDefinition row in DutyCatalog.Rows.Where(r => r.PreviousBuiltInEmployeeName != null))
            {
                string old = row.PreviousBuiltInEmployeeName!;
                AssertEqual(before[old].Id, (await resolver.ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, Duty = row.Duty })).Employee?.Id, "duty " + row.Duty);
                AssertEqual(before[old].Id, (await resolver.ResolveAsync(new StageEmployeeRequest { TenantId = _Tenant, Stage = new PipelineStage(1, old) })).Employee?.Id, "pipeline stage " + old);
                AssertEqual(before[old].Id, (await EmployeeNameLookup.ReadAsync(fx.Db, _Tenant, old))?.Id, "old name " + old);
                AssertEqual(before[old].Id, (await EmployeeNameLookup.ReadAsync(fx.Db, _Tenant, row.BuiltInEmployeeName))?.Id, "new name " + row.BuiltInEmployeeName);
            }

            AssertEqual(before["Ask Armada"].Id, (await EmployeeNameLookup.ReadAsync(fx.Db, _Tenant, "Ask Armada"))?.Id, "Ask Armada is the CEO");
            AssertEqual("CEO", (await EmployeeNameLookup.ReadAsync(fx.Db, _Tenant, "ask armada"))?.Name);
            Employee taken = await fx.HireAsync(fx.AdminA, "Worker");
            AssertEqual(taken.Id, (await EmployeeNameLookup.ReadAsync(fx.Db, _Tenant, "Worker"))?.Id, "an employee that has the name comes first");
            AssertNull(await EmployeeNameLookup.ReadAsync(fx.Db, _Tenant, "Nobody"));
        }

        private static async Task DeclinedAsync(EmployeeFixture fx)
        {
            await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            CompanyReorganizationService service = Service(fx);
            Proposal asked = (await service.ProposeTenantAsync(_Tenant))!;
            AssertTrue(await fx.Db.Proposals.TryAnswerAsync(_Tenant, asked.Id, ProposalStatusEnum.Rejected, new ProposalAnswer { UserId = fx.AdminA.UserId }), "declined");
            for (int i = 0; i < 3; i++) AssertNull(await Service(fx).ProposeTenantAsync(_Tenant), "never asked again");
            CompanyReorganizationPlan plan = await service.PreviewAsync(fx.AdminA);
            AssertTrue(plan.Declined, "the plan says it was declined");
            AssertFalse(plan.InPlace);
            AssertEqual("Ask Armada", (await EmployeeNameLookup.ReadAsync(fx.Db, _Tenant, "CEO"))?.Name, "the new name finds the executive before the change too");
            AssertNotNull((await AllAsync(fx)).SingleOrDefault(e => e.Name == "Ask Armada"), "the organization stays");
            AssertTrue((await service.AdoptAsync(Person(fx), null)).Applied, "a person can still apply it");
        }

        private static async Task FailedAsync(EmployeeFixture fx)
        {
            await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            string last = "";
            foreach (ProposalStatusEnum ended in new[] { ProposalStatusEnum.Failed, ProposalStatusEnum.Expired })
            {
                Proposal asked = await Service(fx).ProposeTenantAsync(_Tenant) ?? throw new InvalidOperationException("not raised before " + ended);
                AssertNotEqual(last, asked.Id);
                last = asked.Id;
                AssertTrue(await fx.Db.Proposals.TryAnswerAsync(_Tenant, asked.Id, ended, new ProposalAnswer()), ended.ToString());
            }

            Proposal again = (await Service(fx).ProposeTenantAsync(_Tenant))!;
            AssertNotNull(again, "raised again");
            AssertTrue(await fx.Db.Proposals.TryAnswerAsync(_Tenant, again.Id, ProposalStatusEnum.Executed, new ProposalAnswer()), "carried out");
            AssertNull(await Service(fx).ProposeTenantAsync(_Tenant));
        }

        private static async Task OwnChoicesAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> before = await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            // The API renames no built-in employee, so this is one renamed in the database.
            Employee judged = before["Judge"];
            judged.Name = "Gatekeeper";
            AssertTrue(await fx.Db.Employees.UpdateAsync(judged, null, 20), "renamed");
            EmployeeWriteResult edited = await fx.Employees.UpdateAsync(fx.AdminA, before["Architect"].Id, new EmployeeUpdateRequest { Title = "Our planner", Description = "Plans our way." });
            AssertEqual(EmployeeWriteStatusEnum.Ok, edited.Status, edited.Message);
            Employee other = await fx.HireAsync(fx.AdminA, "Software Engineer");
            Employee custom = await fx.HireAsync(fx.AdminA, "Data Scientist", before["Ask Armada"]);

            CompanyReorganizationPlan plan = await Service(fx).AdoptAsync(Person(fx), null);
            AssertEqual("", String.Join(" | ", plan.Steps.Where(s => !s.Done).Select(s => s.EmployeeName + ": " + s.Error)));
            CompanyReorganizationStep judge = plan.Steps.Single(s => s.EmployeeId == before["Judge"].Id);
            AssertEqual(CompanyReorganizationStepKindEnum.KeepName, judge.Kind);
            AssertContains("a person renamed it", judge.Note ?? "");
            AssertContains("Software Engineer", plan.Steps.Single(s => s.EmployeeId == before["Worker"].Id).Note ?? "", "the taken name is named");

            List<Employee> after = await AllAsync(fx);
            string manager = after.Single(e => e.Name == "Engineering Manager").Id;
            AssertEqual("Gatekeeper", after.Single(e => e.Id == before["Judge"].Id).Name);
            AssertEqual(manager, after.Single(e => e.Id == before["Judge"].Id).ParentEmployeeId, "it is still placed");
            AssertEqual("Worker", after.Single(e => e.Id == before["Worker"].Id).Name);
            AssertEqual(manager, after.Single(e => e.Id == before["Worker"].Id).ParentEmployeeId);
            Employee architect = after.Single(e => e.Id == before["Architect"].Id);
            AssertEqual("Principal Architect|Our planner|Plans our way.", architect.Name + "|" + architect.Title + "|" + architect.Description, "a title and description a person wrote stay");
            AssertNull(after.Single(e => e.Id == other.Id).ParentEmployeeId, "the person's own employee is left alone");
            AssertEqual(before["Ask Armada"].Id, after.Single(e => e.Id == custom.Id).ParentEmployeeId, "a custom report of Ask Armada reports to the CEO");
            AssertTrue((await Service(fx).PlanAsync(_Tenant)).InPlace, "kept names leave nothing to do");
        }

        private static async Task RetiredAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> before = await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            AssertTrue(await fx.Db.Employees.RetireAsync(before["Linter"], null, null), "retired");
            await Service(fx).AdoptAsync(Person(fx), null);
            List<Employee> after = await AllAsync(fx);
            AssertEqual(EmployeeStatusEnum.Retired, after.Single(e => e.Id == before["Linter"].Id).Status);
            AssertFalse(after.Any(e => e.Name == "Code Quality Engineer"), "nobody is added in its place");
        }

        private static async Task FreezesAsync(EmployeeFixture fx)
        {
            Dictionary<string, Employee> before = await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            Freeze tenant = await fx.Db.Freezes.CreateAsync(new Freeze { TenantId = _Tenant, Scope = FreezeScopeEnum.Tenant, ScopeId = _Tenant, Reason = "audit" });
            string refused = "";
            try
            {
                await Service(fx).AdoptAsync(Person(fx), null);
            }
            catch (InvalidOperationException ex)
            {
                refused = ex.Message;
            }

            AssertContains(tenant.Id, refused, "a frozen tenant is refused, naming the freeze");
            AssertEqual(before.Count, (await AllAsync(fx)).Count, "nothing changed");

            using EmployeeFixture second = await EmployeeFixture.CreateAsync();
            Dictionary<string, Employee> own = await EarlierOrganization.CreateAsync(second.Db, _Tenant);
            await second.Db.Freezes.CreateAsync(new Freeze { TenantId = _Tenant, Scope = FreezeScopeEnum.Employee, ScopeId = own["Worker"].Id, Reason = "looking" });
            CompanyReorganizationPlan plan = await Service(second).AdoptAsync(Person(second), null);
            AssertContains("freeze", plan.Steps.Single(s => s.EmployeeId == own["Worker"].Id).Error ?? "", "the step says why");
            Employee held = (await AllAsync(second)).Single(e => e.Id == own["Worker"].Id);
            AssertEqual("Worker", held.Name);
            AssertEqual(own["Ask Armada"].Id, held.ParentEmployeeId);
            AssertTrue((await AllAsync(second)).Any(e => e.Name == "Principal Architect"), "the others move");
        }

        private static async Task PersonsOnlyAsync(EmployeeFixture fx)
        {
            await EarlierOrganization.CreateAsync(fx.Db, _Tenant);
            AuthContext token = AuthContext.Authenticated(_Tenant, fx.AdminA.UserId!, false, true, "Bearer", "crd_token");
            AssertFalse((await Service(fx).PreviewAsync(token)).InPlace, "a token previews");
            await AssertThrowsAsync<PersonOnlyException>(() => Service(fx).AdoptAsync(token, null), "a token applies");
            AssertNotNull((await AllAsync(fx)).SingleOrDefault(e => e.Name == "Ask Armada"), "nothing changed");
        }

        private static async Task NewTenantAsync(EmployeeFixture fx)
        {
            await Seeds(fx).SeedTenantAsync(_Tenant);
            CompanyReorganizationPlan plan = await Service(fx).PlanAsync(_Tenant);
            AssertTrue(plan.InPlace, plan.Describe());
            AssertNull(await Service(fx).ProposeTenantAsync(_Tenant));
        }

        private static AuthContext Person(EmployeeFixture fx)
        {
            AuthContext person = AuthContext.Authenticated(_Tenant, fx.AdminA.UserId!, false, true, "Session");
            person.CredentialKind = CredentialKindEnum.Session;
            person.CredentialClient = CredentialClientEnum.Dashboard;
            return person;
        }

        private static Task<List<Employee>> AllAsync(EmployeeFixture fx)
        {
            return fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(_Tenant));
        }

        private static CompanyReorganizationService Service(EmployeeFixture fx)
        {
            return new CompanyReorganizationService(fx.Db, fx.Employees);
        }

        private static EmployeeSeedService Seeds(EmployeeFixture fx)
        {
            LoggingModule logging = LocalLogging.Create();
            return new EmployeeSeedService(fx.Db, fx.Employees, logging);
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
