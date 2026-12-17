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
                Case("fresh_tenants", "Every tenant of a new database gets its own executive with the shared staff under it, and a second run writes nothing", TestTags.Positive, FreshAsync),
                Case("upgraded_tenant", "Employees the upgrade left without a manager come under the executive: tenant-wide ones shared, a person's own not, and no second copy of a built-in", TestTags.Positive, UpgradedAsync),
                Case("choices_of_a_person_stay", "What a person moved, unshared, gave other duties or made a root stays as it is", TestTags.Negative, ChoicesStayAsync),
                Case("taken_names", "An employee of the tenant that already has a built-in name keeps it, and the built-in one takes another", TestTags.Negative, TakenNamesAsync),
                Case("later_tenant", "A tenant created with its owner gets its organization at once", TestTags.Positive, LaterTenantAsync),
                Case("concurrent_seeding", "Two Admirals that seed the same tenant at once leave one organization", TestTags.Reliability, ConcurrentAsync)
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
                List<Employee> staff = await ReportsAsync(fx, executive);
                AssertEqual(EmployeeSeedService.Staff.Count, staff.Count, "staff of " + tenant.Id);
                foreach (BuiltInEmployee expected in EmployeeSeedService.Staff)
                {
                    Employee member = staff.Single(e => e.Name == expected.Name);
                    AssertEqual(expected.Duty, member.Duties.Single());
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
            List<Employee> staff = await ReportsAsync(fx, executive);
            AssertEqual(EmployeeSeedService.Staff.Count + 3, staff.Count, "the staff, two custom roles and the retired one: " + String.Join(", ", staff.Select(e => e.Name)));
            AssertTrue(staff.Any(e => e.Id == worker.Id && e.Shared), "the Worker of the upgrade, shared");
            AssertTrue(staff.Any(e => e.Id == oldSpelling.Id && e.Shared), "the test engineer under its old spelling");
            AssertTrue(staff.Any(e => e.Id == custom.Id && e.Shared && !e.IsBuiltIn), "the tenant-wide custom role, shared");
            Employee placed = staff.Single(e => e.Id == own.Id);
            AssertFalse(placed.Shared, "a person's own role is not shared");
            AssertEqual(ScopeEnum.UserSpecific, placed.Scope);
            AssertEqual(fx.UserA.UserId, placed.UserId);
            AssertEqual(EmployeeStatusEnum.Retired, staff.Single(e => e.Id == retired.Id).Status);
            AssertEqual(1, (await fx.Db.EmployeeRevisions.EnumerateAsync(EmployeeFixture.TenantA, worker.Id, new EnumerationQuery())).TotalRecords, "a new manager is no new definition");
            AssertEqual(1, (await fx.Tree.ReadTreesAsync(EmployeeFixture.TenantA, true)).Objects.Count, "one tree, retired ones included");
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "a second run");
        }

        private static async Task ChoicesStayAsync(EmployeeFixture fx)
        {
            Employee custom = await UpgradeAsync(fx, "Custom", DutyEnum.General, e => e.IsBuiltIn = false);
            await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA);
            Employee hired = await fx.HireAsync(fx.AdminA, "Director");
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, "Worker")).Id, new EmployeeUpdateRequest { ParentEmployeeId = hired.Id }));
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, "Judge")).Id, new EmployeeUpdateRequest { Shared = false }));
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, (await NamedAsync(fx, "Linter")).Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.General } }));
            await OkAsync(fx.Employees.UpdateAsync(fx.AdminA, custom.Id, new EmployeeUpdateRequest { ParentEmployeeId = "", OwnerUserId = fx.AdminA.UserId }));

            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "nothing is missing");
            AssertEqual(hired.Id, (await NamedAsync(fx, "Worker")).ParentEmployeeId);
            AssertFalse((await NamedAsync(fx, "Judge")).Shared, "still not shared");
            AssertEqual(DutyEnum.General, (await NamedAsync(fx, "Linter")).Duties.Single());
            AssertNull((await NamedAsync(fx, "Custom")).ParentEmployeeId, "a root a person made");
            AssertNull((await NamedAsync(fx, "Director")).ParentEmployeeId, "a root a person hired");
        }

        private static async Task TakenNamesAsync(EmployeeFixture fx)
        {
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker");
            Employee ask = await fx.HireAsync(fx.AdminA, EmployeeSeedService.ExecutiveName);
            await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA);
            Employee executive = await ExecutiveAsync(fx, EmployeeFixture.TenantA);
            AssertEqual(EmployeeSeedService.ExecutiveName + " (built-in)", executive.Name);
            AssertEqual(DutyEnum.Build, (await NamedAsync(fx, "Worker (built-in)")).Duties.Single());
            AssertNull((await NamedAsync(fx, "Worker")).ParentEmployeeId, "the employee that had the name is left alone");
            AssertEqual(worker.Id, (await NamedAsync(fx, "Worker")).Id);
            AssertEqual(ask.Id, (await NamedAsync(fx, EmployeeSeedService.ExecutiveName)).Id);
            AssertEqual(0, await Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA), "a second run");
        }

        private static async Task LaterTenantAsync(EmployeeFixture fx)
        {
            TenantProvisioningService provisioning = new TenantProvisioningService(fx.Db, new ArmadaSettings(), Logging()) { EmployeeSeeds = Seeds(fx) };
            TenantCreateResult created = await provisioning.CreateWithOwnerAsync(new TenantMetadata("later"), new TenantOwnerRequest { Email = "later@example.com", Password = "long enough password" }, false, null);
            AssertEqual(EmployeeSeedService.Staff.Count, (await ReportsAsync(fx, await ExecutiveAsync(fx, created.Id))).Count);
        }

        private static async Task ConcurrentAsync(EmployeeFixture fx)
        {
            await Task.WhenAll(Enumerable.Range(0, 4).Select(i => Task.Run(() => Seeds(fx).SeedTenantAsync(EmployeeFixture.TenantA))));
            AssertEqual(EmployeeSeedService.Staff.Count, (await ReportsAsync(fx, await ExecutiveAsync(fx, EmployeeFixture.TenantA))).Count);
            List<Employee> all = await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA));
            AssertEqual(EmployeeSeedService.Staff.Count + 1, all.Count, String.Join(", ", all.Select(e => e.Name)));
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
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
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
