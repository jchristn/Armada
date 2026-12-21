namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Json;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Commands;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.13: a revision holds the text of the prompt template it was written with, an edit of a template writes one
    /// revision per employee that names it and no more, and the doctor finds placeholders nothing fills. Runs on the
    /// configured provider.
    /// </summary>
    public sealed class EmployeeTemplateTextSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.EmployeeTemplateText";
        private const string _Template = "employee.sample";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("revision_holds_the_text", "A revision holds the text its template had, and a later edit does not change it", TestTags.Positive, HoldsAsync),
                Case("one_revision_per_employee", "An edit writes one revision for each of 205 employees that name the template, none for others, and none when the text is the same", TestTags.Positive, BoundedAsync),
                Case("private_text_stays_private", "A template private to another tenant or person is refused as if it did not exist, so its text reaches no revision", TestTags.Negative, PrivateAsync),
                Case("rollback_leaves_the_template", "A rollback keeps the template's present text, and one that would change only that text is refused", TestTags.Negative, RollbackAsync),
                Case("startup_finishes_an_edit", "An edit whose revisions were never written is finished at startup, once", TestTags.Reliability, StartupAsync),
                Case("concurrent_edits_converge", "After edits at the same time, every employee's revision holds the last text", TestTags.Reliability, ConcurrentAsync),
                new TestCaseDescriptor(SuiteId, "every_surface_records", "An edit and a reset over REST and MCP write a revision for the built-in employee with its author", ct => SurfacesAsync(),
                    tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "doctor_finds_unfilled", "The doctor names each stored template that holds a placeholder nothing fills, and what replaced a renamed one", ct => DoctorAsync(),
                    tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Template text in employee revisions (AG-1.13)", cases);
        }

        private static async Task HoldsAsync(EmployeeFixture fx)
        {
            await TemplateAsync(fx, _Template, "first");
            Employee employee = await HireAsync(fx, "Holder");
            AssertEqual("first", (await RevisionAsync(fx, employee, 1)).Definition.PromptTemplateContent);
            AssertEqual(1, await EditAsync(fx, "second", fx.AdminA));
            EmployeeRevision second = await RevisionAsync(fx, employee, 2);
            AssertEqual("second", second.Definition.PromptTemplateContent);
            AssertEqual(fx.AdminA.UserId, second.AuthorUserId);
            AssertEqual(EmployeeRevisionOriginEnum.Person, second.Origin);
            AssertContains(_Template, second.Reason ?? "");
            AssertEqual(second.Definition.ComputeHash(), second.ContentHash);
            AssertEqual(second.Id, (await fx.Db.Employees.ReadAsync(employee.Id))!.CurrentRevisionId);
            AssertEqual("first", (await RevisionAsync(fx, employee, 1)).Definition.PromptTemplateContent, "the old revision is as it was");

            EmployeeWriteResult title = await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { Title = "Lead" });
            AssertNull(title.Revision, "a title writes no revision, with a template as without");
            EmployeeWriteResult missing = await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { PromptTemplateName = "employee.nowhere" });
            AssertEqual(EmployeeWriteStatusEnum.Invalid, missing.Status, "a template nobody stored is refused");
        }

        private static async Task BoundedAsync(EmployeeFixture fx)
        {
            const int users = 205;
            await TemplateAsync(fx, _Template, "first");
            await TemplateAsync(fx, "employee.other", "other");
            for (int i = 0; i < users; i++) await HireAsync(fx, "User " + i);
            Employee other = await HireAsync(fx, "Other", "employee.other");
            Employee retired = await HireAsync(fx, "Retired");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Employees.RetireAsync(fx.AdminA, retired.Id)).Status);

            AssertEqual(users, await EditAsync(fx, "second", fx.AdminA), "one per employee that names the template");
            AssertEqual(0, await EditAsync(fx, "second", fx.AdminA), "the same text again");
            AssertEqual(0, await fx.Employees.RecordTemplateTextAsync(fx.AdminA, "employee.nowhere"), "a template that does not exist");
            List<Employee> all = await fx.Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(EmployeeFixture.TenantA));
            foreach (Employee employee in all)
            {
                long expected = employee.Id == other.Id || employee.Id == retired.Id ? 1 : 2;
                AssertEqual(expected, (await fx.Db.EmployeeRevisions.EnumerateAsync(employee.TenantId!, employee.Id, new EnumerationQuery())).TotalRecords, employee.Name);
            }
        }

        private static async Task PrivateAsync(EmployeeFixture fx)
        {
            await fx.Db.PromptTemplates.CreateAsync(new PromptTemplate("employee.tenant_b", "secret of B") { TenantId = EmployeeFixture.TenantB });
            await fx.Db.PromptTemplates.CreateAsync(new PromptTemplate("employee.person", "secret of a person") { TenantId = EmployeeFixture.TenantA, UserId = fx.OtherA.UserId, Scope = ScopeEnum.UserSpecific });
            EmployeeWriteResult foreign = await fx.Employees.CreateAsync(fx.AdminA, new Employee("Foreign", "employee.tenant_b"));
            EmployeeWriteResult nosy = await fx.Employees.CreateAsync(fx.UserA, new Employee("Nosy", "employee.person"));
            EmployeeWriteResult nowhere = await fx.Employees.CreateAsync(fx.AdminA, new Employee("Nowhere", "employee.nowhere"));
            Employee own = await HireAsync(fx, "Own", "employee.person", fx.OtherA);
            AssertEqual(EmployeeWriteStatusEnum.Invalid, nosy.Status, "another person's template");
            AssertEqual(EmployeeWriteStatusEnum.Invalid, foreign.Status, "another tenant's template");
            AssertEqual(nowhere.Message!.Replace("nowhere", "tenant_b", StringComparison.Ordinal), foreign.Message, "the refusal does not say that it exists");
            AssertEqual("secret of a person", (await RevisionAsync(fx, own, 1)).Definition.PromptTemplateContent);
            AssertEqual(0, await fx.Employees.RecordAllTemplateTextsAsync(), "and none is written later");
        }

        private static async Task RollbackAsync(EmployeeFixture fx)
        {
            await TemplateAsync(fx, _Template, "first");
            Employee employee = await HireAsync(fx, "Rolls");
            await EditAsync(fx, "second", fx.AdminA);
            EmployeeWriteResult textOnly = await fx.Employees.RollbackAsync(fx.AdminA, employee.Id, 1);
            AssertEqual(EmployeeWriteStatusEnum.Invalid, textOnly.Status);
            AssertContains(_Template, textOnly.Message ?? "");

            await fx.Employees.UpdateAsync(fx.AdminA, employee.Id, new EmployeeUpdateRequest { Description = "changed" });
            EmployeeWriteResult back = await fx.Employees.RollbackAsync(fx.AdminA, employee.Id, 1);
            AssertEqual(EmployeeWriteStatusEnum.Ok, back.Status, back.Message);
            AssertNull(back.Employee!.Description);
            AssertEqual("second", back.Revision!.Definition.PromptTemplateContent, "the text that is in use, not the old one");
            AssertEqual("second", (await fx.Db.PromptTemplates.ReadByNameAsync(_Template))!.Content, "the template is untouched");
        }

        private static async Task StartupAsync(EmployeeFixture fx)
        {
            PromptTemplate template = await TemplateAsync(fx, _Template, "first");
            Employee employee = await HireAsync(fx, "Behind");
            template.Content = "second";
            await fx.Db.PromptTemplates.UpdateAsync(template);
            AssertEqual(1, await fx.Employees.RecordAllTemplateTextsAsync());
            AssertEqual(0, await fx.Employees.RecordAllTemplateTextsAsync());
            EmployeeRevision revision = await RevisionAsync(fx, employee, 2);
            AssertEqual(EmployeeRevisionOriginEnum.Upgrade, revision.Origin);
            AssertEqual("second", revision.Definition.PromptTemplateContent);
        }

        private static async Task ConcurrentAsync(EmployeeFixture fx)
        {
            await TemplateAsync(fx, _Template, "first");
            List<Employee> employees = new List<Employee>();
            for (int i = 0; i < 5; i++) employees.Add(await HireAsync(fx, "Racer " + i));
            await Task.WhenAll(Enumerable.Range(0, 6).Select(i => Task.Run(() => EditAsync(fx, "edit " + i, fx.AdminA))));
            string last = (await fx.Db.PromptTemplates.ReadByNameAsync(_Template))!.Content;
            foreach (Employee employee in employees)
            {
                Employee read = (await fx.Db.Employees.ReadAsync(employee.Id))!;
                AssertEqual(last, (await fx.Db.EmployeeRevisions.ReadAsync(read.TenantId!, read.CurrentRevisionId!))!.Definition.PromptTemplateContent, employee.Name);
                AssertTrue((await fx.Db.EmployeeRevisions.EnumerateAsync(read.TenantId!, read.Id, new EnumerationQuery())).TotalRecords <= 7, "at most one per edit");
            }
        }

        private static async Task SurfacesAsync()
        {
            using SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null);
            await server.StartAsync();
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(server.Settings.Database, quiet);
            await db.InitializeAsync();
            string tenantId = Armada.Core.Constants.DefaultTenantId;
            using HttpClient rest = server.CreateRestClient(true);
            using HttpClient mcp = server.CreateMcpClient(true);
            const string path = "/api/v1/prompt-templates/employee.judge";

            EmployeeRevision seeded = await CurrentAsync(db, tenantId);
            AssertEqual(1, seeded.Number, "the server seeded the built-in employees once");
            AssertContains("judge", seeded.Definition.PromptTemplateContent ?? "");
            (await rest.PutAsJsonAsync(path, new { Content = "REST text" })).EnsureSuccessStatusCode();
            EmployeeRevision edited = await CurrentAsync(db, tenantId);
            AssertEqual("REST text", edited.Definition.PromptTemplateContent);
            AssertNotNull(edited.AuthorUserId, "the author");
            (await rest.PutAsJsonAsync(path, new { Description = "Only the description" })).EnsureSuccessStatusCode();
            (await rest.PostAsync(path + "/reset", null)).EnsureSuccessStatusCode();
            EmployeeRevision reset = await CurrentAsync(db, tenantId);
            AssertNotEqual("REST text", reset.Definition.PromptTemplateContent);

            await McpTestCalls.CallToolAsync(mcp, "update_prompt_template", new { name = "employee.judge", content = "MCP text" });
            AssertEqual("MCP text", (await CurrentAsync(db, tenantId)).Definition.PromptTemplateContent);
            await McpTestCalls.CallToolAsync(mcp, "reset_prompt_template", new { name = "employee.judge" });
            EmployeeRevision last = await CurrentAsync(db, tenantId);
            AssertEqual(reset.Definition.PromptTemplateContent, last.Definition.PromptTemplateContent);

            TenantCreateResult? tenant = await (await rest.PostAsJsonAsync("/api/v1/tenants", new { Name = "later over REST" })).Content.ReadFromJsonAsync<TenantCreateResult>();
            AssertNotNull(await db.Employees.ReadByNameAsync(tenant!.Id, EmployeeSeedService.ExecutiveName), "a tenant created over REST has its executive");
        }

        private static Task DoctorAsync()
        {
            List<string> findings = DoctorCommand.PromptTemplateFindings(new List<PromptTemplate>
            {
                new PromptTemplate("mission.custom", "{MissionTitle} for {MissionEmployee} as {Duty} {\"json\": 1} {id} {}"),
                new PromptTemplate("employee.worker", "{PersonaPrompt} {Typo} {missionTitle} {Typo}"),
                new PromptTemplate("executive.system", "Work on {VesselName}."),
                new PromptTemplate("landing.pr_body", "{MissionTitle} {CaptainName}")
            });
            AssertEqual(3, findings.Count, String.Join(" | ", findings));
            AssertContains("employee.worker holds {PersonaPrompt} (now {EmployeePrompt}), {Typo}, {missionTitle},", findings[0]);
            AssertContains("executive.system holds {VesselName}", findings[1]);
            AssertContains("landing.pr_body holds {CaptainName}", findings[2]);

            using TestDatabase database = TestDatabaseHelper.CreateDatabaseAsync().GetAwaiter().GetResult();
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            PromptTemplateService templates = new PromptTemplateService(database.Driver, quiet);
            List<PromptTemplate> shipped = templates.GetEmbeddedDefaultNames().Select(name => new PromptTemplate(name, templates.GetEmbeddedDefault(name)!)).ToList();
            AssertEqual("", String.Join(" | ", DoctorCommand.PromptTemplateFindings(shipped)), "the templates Armada ships");
            return Task.CompletedTask;
        }

        private static async Task<EmployeeRevision> CurrentAsync(DatabaseDriver db, string tenantId)
        {
            Employee judge = (await db.Employees.ReadByNameAsync(tenantId, BuiltInEmployeeNames.CodeReviewer))!;
            return (await db.EmployeeRevisions.ReadAsync(tenantId, judge.CurrentRevisionId!))!;
        }

        private static Task<PromptTemplate> TemplateAsync(EmployeeFixture fx, string name, string content)
        {
            return fx.Db.PromptTemplates.CreateAsync(new PromptTemplate(name, content) { TenantId = EmployeeFixture.TenantA });
        }

        private static async Task<int> EditAsync(EmployeeFixture fx, string content, AuthContext caller)
        {
            PromptTemplate template = (await fx.Db.PromptTemplates.ReadByNameAsync(_Template))!;
            template.Content = content;
            await fx.Db.PromptTemplates.UpdateAsync(template);
            return await fx.Employees.RecordTemplateTextAsync(caller, _Template);
        }

        private static async Task<Employee> HireAsync(EmployeeFixture fx, string name, string template = _Template, AuthContext? caller = null)
        {
            EmployeeWriteResult result = await fx.Employees.CreateAsync(caller ?? fx.AdminA, new Employee(name, template));
            AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, result.Message);
            return result.Employee!;
        }

        private static async Task<EmployeeRevision> RevisionAsync(EmployeeFixture fx, Employee employee, int number)
        {
            return (await fx.Db.EmployeeRevisions.ReadByNumberAsync(employee.TenantId!, employee.Id, number)) ?? throw new InvalidOperationException(employee.Name + " has no revision " + number);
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
