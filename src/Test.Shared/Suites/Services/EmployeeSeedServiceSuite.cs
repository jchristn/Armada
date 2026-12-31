namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Organization;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.8: every tenant gets one built-in executive with the built-in employees under it, whatever state its
    /// employees are in, and a second run changes nothing. Runs on the configured provider.
    /// </summary>
    public sealed class EmployeeSeedServiceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.EmployeeSeedService";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("fresh_tenants", "Every tenant of a new database gets the company structure: a CEO, the managers and the shared staff below them, and a second run writes nothing", TestTags.Positive, FreshAsync),
                Case("upgraded_tenant", "The built-in employees the upgrade left take their place and name in the company structure with their ids, custom ones come under the CEO: tenant-wide ones shared, a person's own not, and no second copy of a built-in", TestTags.Positive, UpgradedAsync),
                Case("choices_of_a_person_stay", "What a person moved, unshared, gave other duties or made a root stays as it is", TestTags.Negative, ChoicesStayAsync),
                Case("taken_names", "An employee of the tenant that already has a built-in name keeps it, and the built-in one takes another", TestTags.Negative, TakenNamesAsync),
                Case("devops_engineer_joins_an_existing_company", "A tenant whose company structure is older gets the DevOps Engineer below VP Engineering once, with VP Engineering's untouched description; a description a person wrote, and other employees, stay", TestTags.Positive, OperateJoinsAsync),
                Case("devops_engineer_name_taken", "A tenant that has its own DevOps Engineer keeps it as it is; the built-in one takes another name and is not added again after a person changed its duty", TestTags.Negative, OperateNameTakenAsync),
                Case("later_tenant", "A tenant created with its owner gets its organization at once", TestTags.Positive, LaterTenantAsync),
                Case("concurrent_seeding", "Two Admirals that seed the same tenant at once leave one organization", TestTags.Reliability, ConcurrentAsync),
                Case("interrupted_seeding", "A seeding that finds only the executive of another one completes the company structure", TestTags.Reliability, InterruptedAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Built-in executive and its staff (AG-1.8)", cases);
        }

        private static async Task FreshAsync(EmployeeFixture fx)
        {
            EmployeeSeedService seeds = Seeds(fx);
            await seeds.SeedAsync();
            List<TenantMetadata> tenants = await fx.Db.Tenants.EnumerateAsync();
            AssertTrue(tenants.Count >= 3, "the default tenant and the two of the fixture");
            PromptTemplateService templates = new PromptTemplateService(fx.Db, Logging());
            foreach (BuiltInEmployee member in EmployeeSeedService.Staff)
                AssertTrue(templates.GetEmbeddedDefault(member.PromptTemplateName) != null, "PromptTemplateService has no embedded default " + member.PromptTemplateName + " for " + member.Name + " (docs/DUTIES.md, step 3)");
            foreach (TenantMetadata tenant in tenants)
            {
                Employee executive = await ExecutiveAsync(fx, tenant.Id);
                AssertEqual(EmployeeSeedService.ExecutiveName, executive.Name);
                AssertTrue(executive.IsBuiltIn && executive.HasOffice, "built in, with an office");
                AssertNull(executive.OwnerUserId, "the built-in executive answers to nobody in particular");
                AssertEqual("CEO", executive.Name);
                AssertEqual("Converse,Manage", String.Join(",", executive.Duties.OrderBy(d => d.ToString(), StringComparer.Ordinal)));
                List<Employee> staff = await CompanyAsync(fx, tenant.Id);
                foreach (BuiltInEmployee expected in EmployeeSeedService.Staff)
                {
                    Employee member = staff.Single(e => e.Name == expected.Name);
                    AssertEqual(String.Join(",", CompanyStructure.ForDuty(expected.Duty)!.Duties), String.Join(",", member.Duties), "duties of " + expected.Name);
                    AssertEqual(expected.Duty, member.Duties[0]);
                    AssertEqual(expected.PromptTemplateName, member.PromptTemplateName);
                    AssertTrue(member.IsBuiltIn && member.Shared && !member.HasOffice, expected.Name + " is built in, shared and has no office");
                    AssertEqual(EmployeeRevisionOriginEnum.Upgrade, (await fx.Db.EmployeeRevisions.ReadByNumberAsync(tenant.Id, member.Id, 1))!.Origin);
                }
            }

            AssertEqual(1, (await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA)).Objects.Count, "one tree");
            AssertEqual(0, await seeds.SeedAsync(), "a second run");
            AssertEqual(0, await Seeds(fx).SeedAsync(), "a run after a restart");
        }

        private static async Task UpgradedAsync(EmployeeFixture fx)
        {
            Employee worker = await UpgradeAsync(fx, "Worker", DutyEnum.Build);
            Employee oldSpelling = await UpgradeAsync(fx, "TestEngineer", DutyEnum.Test);
            Employee custom = await UpgradeAsync(fx, "Security Reviewer", DutyEnum.General, e => e.IsBuiltIn = false);
            Employee own = await UpgradeAsync(fx, "My Reviewer", DutyEnum.General, e =>
            {
                e.IsBuiltIn = false;
                e.Scope = ScopeEnum.UserSpecific;
                e.UserId = fx.UserA.UserId;
                e.OwnerUserId = fx.UserA.UserId;
            });
            Employee retired = await UpgradeAsync(fx, "Old Role", DutyEnum.General);
            AssertTrue(await fx.Db.Employees.RetireAsync(retired, null, null), "retired");

            AssertTrue(await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA) > 0);
            Employee executive = await ExecutiveAsync(fx, EmployeeFixture.TenantA);
            List<Employee> company = await CompanyAsync(fx, EmployeeFixture.TenantA);
            AssertTrue(company.Any(e => e.Id == worker.Id && e.Shared && e.Name == "Software Engineer"), "the Worker of the upgrade, shared, under its new name");
            AssertTrue(company.Any(e => e.Id == oldSpelling.Id && e.Shared && e.Name == "QA Engineer"), "the test engineer under its old spelling");
            List<Employee> staff = await ReportsAsync(fx, executive);
            AssertEqual(5, staff.Count, "two vice presidents, two custom roles and the retired one: " + String.Join(", ", staff.Select(e => e.Name)));
            AssertTrue(staff.Any(e => e.Id == custom.Id && e.Shared && !e.IsBuiltIn), "the tenant-wide custom role, shared");
            Employee placed = staff.Single(e => e.Id == own.Id);
            AssertFalse(placed.Shared, "a person's own role is not shared");
            AssertEqual(ScopeEnum.UserSpecific, placed.Scope);
            AssertEqual(fx.UserA.UserId, placed.UserId);
            AssertEqual(EmployeeStatusEnum.Retired, staff.Single(e => e.Id == retired.Id).Status);
            AssertEqual(1, (await fx.Db.EmployeeRevisions.EnumerateAsync(EmployeeFixture.TenantA, custom.Id, new EnumerationQuery())).TotalRecords, "a new manager is no new definition");
            AssertEqual(1, (await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA, true)).Objects.Count, "one tree, retired ones included");
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "a second run");
        }

        private static async Task ChoicesStayAsync(EmployeeFixture fx)
        {
            Employee custom = await UpgradeAsync(fx, "Custom", DutyEnum.General, e => e.IsBuiltIn = false);
            await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA);
            Employee hired = await fx.HireAsync(fx.AdminA, "Director");
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, "Software Engineer")).Id, new EmployeeUpdateRequest { ParentEmployeeId = hired.Id }));
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, "Code Reviewer")).Id, new EmployeeUpdateRequest { Shared = false }));
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, "Code Quality Engineer")).Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.General } }));
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, custom.Id, new EmployeeUpdateRequest { ParentEmployeeId = "", OwnerUserId = fx.AdminA.UserId }));

            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "nothing is missing");
            AssertEqual(hired.Id, (await NamedAsync(fx, "Software Engineer")).ParentEmployeeId);
            AssertFalse((await NamedAsync(fx, "Code Reviewer")).Shared, "still not shared");
            AssertEqual(DutyEnum.General, (await NamedAsync(fx, "Code Quality Engineer")).Duties.Single());
            AssertNull((await NamedAsync(fx, "Custom")).ParentEmployeeId, "a root a person made");
            AssertNull((await NamedAsync(fx, "Director")).ParentEmployeeId, "a root a person hired");
        }

        private static async Task TakenNamesAsync(EmployeeFixture fx)
        {
            Employee worker = await fx.HireAsync(fx.AdminA, "Software Engineer");
            Employee ask = await fx.HireAsync(fx.AdminA, EmployeeSeedService.ExecutiveName);
            await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA);
            Employee executive = await ExecutiveAsync(fx, EmployeeFixture.TenantA);
            AssertEqual(EmployeeSeedService.ExecutiveName + " (built-in)", executive.Name);
            AssertEqual(DutyEnum.Build, (await NamedAsync(fx, "Software Engineer (built-in)")).Duties.Single());
            AssertNull((await NamedAsync(fx, "Software Engineer")).ParentEmployeeId, "the employee that had the name is left alone");
            AssertEqual(worker.Id, (await NamedAsync(fx, "Software Engineer")).Id);
            AssertEqual(ask.Id, (await NamedAsync(fx, EmployeeSeedService.ExecutiveName)).Id);
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "a second run");
        }

        // The company structure as it was before the DevOps Engineer: everyone but that role.
        private static async Task OlderCompanyAsync(EmployeeFixture fx, string? vpDescription)
        {
            Dictionary<string, Employee> made = new Dictionary<string, Employee>();
            foreach (CompanyRole role in CompanyStructure.Roles.Where(r => r.StaffDuty != DutyEnum.Operate))
            {
                Employee employee = new Employee(role.Name, role.PromptTemplateName)
                {
                    TenantId = EmployeeFixture.TenantA, IsBuiltIn = true, HasOffice = role.IsExecutive, Shared = !role.IsExecutive, Duties = role.Duties.ToList(), Title = role.Title,
                    Description = role.Key == "vp-engineering" ? vpDescription : role.Description,
                    ParentEmployeeId = role.ManagerKey == null ? null : made[role.ManagerKey].Id
                };
                made[role.Key] = await fx.Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null);
            }
        }

        private static async Task OperateJoinsAsync(EmployeeFixture fx)
        {
            CompanyRole vp = CompanyStructure.Find("vp-engineering")!;
            await OlderCompanyAsync(fx, vp.PreviousDescription);
            Dictionary<string, Employee> before = (await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA))).ToDictionary(e => e.Id);
            AssertEqual(2, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "one employee and one description");

            List<Employee> company = await CompanyAsync(fx, EmployeeFixture.TenantA);
            Employee added = company.Single(e => !before.ContainsKey(e.Id));
            AssertEqual("DevOps Engineer", added.Name);
            AssertEqual(DutyEnum.Operate, added.Duties.Single());
            AssertEqual("employee.devops_engineer", added.PromptTemplateName);
            AssertTrue(added.Shared && added.IsBuiltIn && !added.HasOffice);
            AssertContains("DevOps Engineer", (await NamedAsync(fx, "VP Engineering")).Description ?? "", "the description Armada wrote is brought up to date");
            foreach (Employee other in company.Where(e => before.ContainsKey(e.Id) && e.Name != "VP Engineering"))
                AssertEqual(before[other.Id].CurrentRevisionId, other.CurrentRevisionId, other.Name + " is untouched");

            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "a second start adds nothing");
            StageEmployeeResolution stage = await new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = EmployeeFixture.TenantA, Duty = DutyEnum.Operate });
            AssertEqual(added.Id, stage.Employee?.Id, "a mission with the duty alone goes to it");
        }

        private static async Task OperateNameTakenAsync(EmployeeFixture fx)
        {
            await OlderCompanyAsync(fx, "Runs our engineering.");
            Employee own = await fx.HireAsync(fx.AdminA, "DevOps Engineer");
            AssertEqual(1, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA));
            Employee kept = await NamedAsync(fx, "DevOps Engineer");
            AssertEqual(own.Id, kept.Id);
            AssertEqual(own.CurrentRevisionId, kept.CurrentRevisionId, "it is left as it was");
            AssertEqual("Runs our engineering.", (await NamedAsync(fx, "VP Engineering")).Description, "a person's text stays");
            Employee builtIn = await NamedAsync(fx, "DevOps Engineer (built-in)");
            AssertEqual(DutyEnum.Operate, builtIn.Duties.Single());
            StageEmployeeResolution stage = await new StageEmployeeResolver(fx.Db).ResolveAsync(new StageEmployeeRequest { TenantId = EmployeeFixture.TenantA, Duty = DutyEnum.Operate });
            AssertEqual(builtIn.Id, stage.Employee?.Id);
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "a second start");

            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, builtIn.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.General } }));
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "a person took the duty away, and nobody is added for it");
        }

        private static async Task LaterTenantAsync(EmployeeFixture fx)
        {
            TenantProvisioningService provisioning = new TenantProvisioningService(fx.Db, new ArmadaSettings(), Logging()) { EmployeeSeeds = Seeds(fx) };
            TenantCreateResult created = await provisioning.CreateWithOwnerAsync(new TenantMetadata("later"), new TenantOwnerRequest { Email = "later@example.com", Password = "long enough password" }, false, null);
            await CompanyAsync(fx, created.Id);
        }

        private static async Task ConcurrentAsync(EmployeeFixture fx)
        {
            await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA))));
            await CompanyAsync(fx, EmployeeFixture.TenantA);
            List<Employee> all = await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA));
            AssertEqual(CompanyStructure.Roles.Count, all.Count, String.Join(", ", all.Select(e => e.Name)));
        }

        // What a second Admiral reads just after the first one made the executive, and what a crash there leaves.
        private static async Task InterruptedAsync(EmployeeFixture fx)
        {
            CompanyRole ceo = CompanyStructure.Find(CompanyStructure.CeoKey)!;
            Employee executive = new Employee(ceo.Name, ceo.PromptTemplateName) { TenantId = EmployeeFixture.TenantA, Duties = ceo.Duties.ToList(), HasOffice = true };
            EmployeeWriteResult made = await fx.Employees.CreateBuiltInAsync(executive, "Built in.");
            AssertEqual(EmployeeWriteStatusEnum.Ok, made.Status, made.Message);
            await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA);
            await CompanyAsync(fx, EmployeeFixture.TenantA);
        }

        // An employee as the move of the employees leaves it: built in, no manager, revision 1 by the upgrade.
        private static async Task<Employee> UpgradeAsync(EmployeeFixture fx, string name, DutyEnum duty, Action<Employee>? change = null)
        {
            Employee employee = new Employee(name, "employee.worker") { TenantId = EmployeeFixture.TenantA, IsBuiltIn = true, Duties = new List<DutyEnum> { duty } };
            change?.Invoke(employee);
            return await fx.Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null);
        }

        private static EmployeeSeedService Seeds(EmployeeFixture fx)
        {
            return new EmployeeSeedService(fx.Db, fx.Employees, Logging());
        }

        private static LoggingModule Logging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static async Task<Employee> NamedAsync(EmployeeFixture fx, string name)
        {
            return (await fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, name)) ?? throw new InvalidOperationException("No employee named " + name);
        }

        private static async Task<Employee> ExecutiveAsync(EmployeeFixture fx, string tenantId)
        {
            List<Employee> found = await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { HasOffice = true });
            AssertEqual(1, found.Count, "executives of " + tenantId);
            AssertNull(found[0].ParentEmployeeId);
            return found[0];
        }

        // The built-in employees of a tenant, each below the manager of its role.
        private static async Task<List<Employee>> CompanyAsync(EmployeeFixture fx, string tenantId)
        {
            List<Employee> builtIn = await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { IsBuiltIn = true });
            string tree = String.Join("\n", CompanyStructure.Roles.Select(r => r.Name + " < " + (r.ManagerKey == null ? "-" : CompanyStructure.Find(r.ManagerKey)!.Name)));
            string found = String.Join("\n", CompanyStructure.Roles.Select(r => builtIn.SingleOrDefault(e => e.Name == r.Name)).Where(e => e != null)
                .Select(e => e!.Name + " < " + (builtIn.SingleOrDefault(m => m.Id == e.ParentEmployeeId)?.Name ?? "-")));
            AssertEqual(tree, found, "company structure of " + tenantId);
            return builtIn;
        }

        private static Task<List<Employee>> ReportsAsync(EmployeeFixture fx, Employee manager)
        {
            return fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(manager.TenantId), new EmployeeCriteria { ParentEmployeeId = manager.Id });
        }

        private static async Task OkAsync(Task<EmployeeWriteResult> write)
        {
            EmployeeWriteResult result = await write;
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, result.Message);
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
