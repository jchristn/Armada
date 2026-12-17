namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.13: the upgrade step that renames the stored persona templates, their placeholders and every reference, and
    /// writes the template text into the revisions. Runs on the configured provider. Each case puts 1.x rows into a
    /// migrated database and runs the step as a migration of its own.
    /// </summary>
    public sealed class EmployeeTemplatesMigrationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.EmployeeTemplatesMigration";
        private const string _Own = "Judge for {MissionPersona}.\n{PersonaPrompt}\nKeep {MissionTitle}, 'quotes' and {\"json\": 1}.";
        private const string _OwnAfter = "Judge for {MissionEmployee}.\n{EmployeePrompt}\nKeep {MissionTitle}, 'quotes' and {\"json\": 1}.";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("renames_rows_placeholders_and_references", "Stored templates, their placeholders, and the names in personas, employees, overrides and revisions are renamed in place, and a second run changes nothing", TestTags.Positive, RenameAsync),
                Case("a_name_in_the_way_moves_aside", "A person's template that already has the new name keeps its text under another name, and what referred to it follows", TestTags.Negative, CollisionAsync),
                Case("untouched_defaults_stay_untouched", "An untouched built-in template of 1.x is still recognized as one afterwards, so seeding adds no copy and no revision", TestTags.Positive, UntouchedAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Rename of the stored persona templates (AG-1.13)", cases);
        }

        private static async Task RenameAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("tplrename", token: ct);
            string templateId;
            string profileId;
            Employee employee;
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                PromptTemplate judge = await db.PromptTemplates.CreateAsync(new PromptTemplate("persona.judge", _Own) { Category = "persona", IsBuiltIn = true, Description = "Judge persona for reviewing personal diffs." }, ct);
                templateId = judge.Id;
                await db.PromptTemplates.CreateAsync(new PromptTemplate("persona.judge.compact.mine", "Mine.") { Category = "persona", TenantId = Constants.DefaultTenantId, Description = "My persona text." }, ct);
                await db.PromptTemplates.CreateAsync(new PromptTemplate("mission.rules", "Rules for {MissionPersona}.") { Category = "mission" }, ct);
                await db.PromptTemplates.CreateAsync(new PromptTemplate("personal.notes", "Not a persona.") { Category = "mission" }, ct);
                ProjectProfile profile = new ProjectProfile { Name = "overrides", TenantId = Constants.DefaultTenantId };
                profile.EmployeeOverrides.Add(new EmployeeOverride { EmployeeName = "Judge", PromptTemplateName = "persona.judge.compact.mine", AdditionalInstructions = "Say \"PromptTemplateName\":\"persona.judge\" as it is." });
                profileId = (await db.ProjectProfiles.CreateAsync(profile, ct)).Id;
                employee = await CreateAsync(db, "Reviewer", "persona.judge", ct);
            }

            for (int run = 0; run < 2; run++)
            {
                using DatabaseDriver db = Driver(isolated, 901 + run);
                await db.InitializeAsync(ct);
                string where = isolated.Type + " run " + run + ": ";
                PromptTemplate renamed = (await db.PromptTemplates.ReadByNameAsync("employee.judge", ct))!;
                AssertEqual(templateId, renamed.Id, where + "renamed in place");
                AssertEqual(_OwnAfter, renamed.Content, where + "placeholders");
                AssertEqual("employee", renamed.Category);
                AssertEqual("Judge employee for reviewing personal diffs.", renamed.Description);
                AssertNull(await db.PromptTemplates.ReadByNameAsync("persona.judge", ct), where + "the old name is gone");
                AssertEqual("My persona text.", (await db.PromptTemplates.ReadByNameAsync("employee.judge.compact.mine", ct))!.Description, where + "a person's description is theirs");
                AssertEqual("Rules for {MissionEmployee}.", (await db.PromptTemplates.ReadByNameAsync("mission.rules", ct))!.Content);
                AssertNotNull(await db.PromptTemplates.ReadByNameAsync("personal.notes", ct), where + "a name that only begins alike");
                EmployeeOverride over = (await db.ProjectProfiles.ReadAsync(profileId, null, ct))!.EmployeeOverrides[0];
                AssertEqual("employee.judge.compact.mine", over.PromptTemplateName);
                AssertEqual("Say \"PromptTemplateName\":\"persona.judge\" as it is.", over.AdditionalInstructions, where + "a person's words");
                AssertEqual("employee.judge", (await db.Employees.ReadAsync(employee.Id, ct))!.PromptTemplateName);
                EmployeeRevision revision = (await db.EmployeeRevisions.ReadByNumberAsync(employee.TenantId!, employee.Id, 1, ct))!;
                AssertEqual("employee.judge", revision.Definition.PromptTemplateName);
                AssertEqual(_OwnAfter, revision.Definition.PromptTemplateContent, where + "the revision holds the text");
                AssertEqual(revision.Definition.ComputeHash(), revision.ContentHash);
                EmployeeService employees = new EmployeeService(db, new OrganizationTreeService(db));
                AssertEqual(0, await employees.RecordAllTemplateTextsAsync(ct), where + "no revision is behind its template");
            }
        }

        private static async Task CollisionAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("tplcollide", token: ct);
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                await db.PromptTemplates.CreateAsync(new PromptTemplate("persona.worker", "Armada's worker."), ct);
                await db.PromptTemplates.CreateAsync(new PromptTemplate("employee.worker", "A person's worker."), ct);
                await CreateAsync(db, "First", "persona.worker", ct);
                await CreateAsync(db, "Second", "employee.worker", ct);
            }

            using DatabaseDriver upgraded = Driver(isolated, 901);
            await upgraded.InitializeAsync(ct);
            AssertEqual("Armada's worker.", (await upgraded.PromptTemplates.ReadByNameAsync("employee.worker", ct))!.Content);
            AssertEqual("A person's worker.", (await upgraded.PromptTemplates.ReadByNameAsync("employee.worker.custom", ct))!.Content);
            Employee second = (await upgraded.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Second", ct))!;
            AssertEqual("employee.worker.custom", second.PromptTemplateName);
            AssertEqual("A person's worker.", (await upgraded.EmployeeRevisions.ReadAsync(second.TenantId!, second.CurrentRevisionId!, ct))!.Definition.PromptTemplateContent);
        }

        private static async Task UntouchedAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("tpluntouched", token: ct);
            int count;
            Employee employee;
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                await new PromptTemplateService(db, Quiet()).SeedDefaultsAsync(ct);
                List<PromptTemplate> templates = await db.PromptTemplates.EnumerateAsync(ct);
                count = templates.Count;
                employee = await CreateAsync(db, "Worker", "persona.worker", ct);
            }

            // Back to the names and placeholders of 1.8.0.
            await isolated.QueryStringsAsync("UPDATE prompt_templates SET name = 'persona.' || substr(name, 10), category = 'persona' WHERE substr(name, 1, 9) = 'employee.'", ct);
            await isolated.QueryStringsAsync("UPDATE prompt_templates SET content = REPLACE(REPLACE(content, '{EmployeePrompt}', '{PersonaPrompt}'), '{MissionEmployee}', '{MissionPersona}')", ct);

            using DatabaseDriver upgraded = Driver(isolated, 901);
            await upgraded.InitializeAsync(ct);
            PromptTemplateService service = new PromptTemplateService(upgraded, Quiet());
            string before = (await upgraded.PromptTemplates.ReadByNameAsync("mission.metadata", ct))!.Content;
            AssertEqual(service.GetEmbeddedDefault("mission.metadata"), before);
            await service.SeedDefaultsAsync(ct);
            AssertEqual(count, (await upgraded.PromptTemplates.EnumerateAsync(ct)).Count, "no template was seeded a second time");
            AssertEqual(0, await new EmployeeService(upgraded, new OrganizationTreeService(upgraded)).RecordAllTemplateTextsAsync(ct), "no revision beside the first");
            AssertNotNull((await upgraded.EmployeeRevisions.ReadByNumberAsync(employee.TenantId!, employee.Id, 1, ct))!.Definition.PromptTemplateContent);
        }

        // An employee as the move of the personas writes it: its revision has the template's name and no text.
        private static Task<Employee> CreateAsync(DatabaseDriver db, string name, string template, CancellationToken ct)
        {
            Employee employee = new Employee(name, template) { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.General } };
            return db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null, ct);
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, int? version = null)
        {
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, Quiet());
            SchemaMigrationDefinition[] further = version.HasValue
                ? new[] { new SchemaMigrationDefinition(version.Value, "Test rename").DataStep(new EmployeeTemplatesDataStep()) }
                : Array.Empty<SchemaMigrationDefinition>();
            driver.SchemaPlan = new SchemaPlan(Array.Empty<SchemaRemoval>(), further);
            return driver;
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, body, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
