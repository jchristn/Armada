namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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
    /// AG-2.13 and AG-2.22: the upgrade steps that rename the executive's template and let tracked work do without a
    /// conversation. Each case puts rows of the old shape into a migrated database and runs the step as a migration of its own.
    /// </summary>
    public sealed class ExecutiveTurnsMigrationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.ExecutiveTurnsMigration";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("template_is_renamed", "ask.system becomes executive.system with the executives and revisions that name it, a second run changes nothing, and an untouched text is brought up to date", TestTags.Positive, RenameAsync),
                Case("own_template_moves_aside", "A person's template that already has the new name keeps its text under another name, and the executive that used it follows", TestTags.Negative, CollisionAsync),
                Case("tracked_work_is_kept", "Tracked work keeps its rows and its conversation, and may then do without one", TestTags.Positive, TrackedWorkAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Upgrade of executive turns and tracked work (AG-2.13, AG-2.22)", cases);
        }

        private static async Task RenameAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("exectpl", token: ct);
            string templateId;
            string profileId;
            Employee executive;
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                templateId = (await db.PromptTemplates.CreateAsync(new PromptTemplate("ask.system", PromptTemplateService.AskSystemLastDefault) { Category = "ask", IsBuiltIn = true }, ct)).Id;
                executive = await CreateAsync(db, "Jarvis", "ask.system", ct);
                ProjectProfile profile = new ProjectProfile { TenantId = Constants.DefaultTenantId, Name = "Overrides", Description = "It names \"ask.system\"." };
                profile.EmployeeOverrides.Add(new EmployeeOverride { EmployeeName = "Jarvis", PromptTemplateName = "ask.system" });
                profileId = (await db.ProjectProfiles.CreateAsync(profile, ct)).Id;
            }

            for (int run = 0; run < 2; run++)
            {
                using DatabaseDriver db = Driver(isolated, new SchemaMigrationDefinition(901 + run, "Test rename").DataStep(new ExecutiveTemplateDataStep()));
                await db.InitializeAsync(ct);
                string where = isolated.Type + " run " + run + ": ";
                PromptTemplate renamed = (await db.PromptTemplates.ReadByNameAsync("executive.system", ct))!;
                AssertEqual(templateId, renamed.Id, where + "renamed in place");
                AssertEqual("executive", renamed.Category);
                AssertNull(await db.PromptTemplates.ReadByNameAsync("ask.system", ct), where + "the old name is gone");
                AssertEqual("executive.system", (await db.Employees.ReadAsync(executive.Id, ct))!.PromptTemplateName);
                ProjectProfile overridden = (await db.ProjectProfiles.ReadAsync(profileId, null, ct))!;
                AssertEqual("executive.system", overridden.EmployeeOverrides.Single().PromptTemplateName, where + "the override follows");
                AssertEqual("It names \"ask.system\".", overridden.Description, where + "a text stays");
                EmployeeRevision revision = (await db.EmployeeRevisions.ReadByNumberAsync(executive.TenantId!, executive.Id, 1, ct))!;
                AssertEqual("executive.system", revision.Definition.PromptTemplateName);
                AssertEqual(revision.Definition.ComputeHash(), revision.ContentHash);
            }

            using DatabaseDriver started = Driver(isolated);
            await started.InitializeAsync(ct);
            PromptTemplateService templates = new PromptTemplateService(started, Quiet());
            await templates.SeedDefaultsAsync(ct);
            PromptTemplate seeded = (await started.PromptTemplates.ReadByNameAsync("executive.system", ct))!;
            AssertEqual(templateId, seeded.Id, "no second template");
            AssertEqual(templates.GetEmbeddedDefault("executive.system"), seeded.Content, "an untouched text gets the new one");
        }

        private static async Task CollisionAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("exectplown", token: ct);
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                await db.PromptTemplates.CreateAsync(new PromptTemplate("ask.system", "Changed by a person.") { Category = "ask", IsBuiltIn = true }, ct);
                await db.PromptTemplates.CreateAsync(new PromptTemplate("executive.system", "Mine."), ct);
                await CreateAsync(db, "First", "ask.system", ct);
                await CreateAsync(db, "Second", "executive.system", ct);
            }

            using DatabaseDriver upgraded = Driver(isolated, new SchemaMigrationDefinition(901, "Test rename").DataStep(new ExecutiveTemplateDataStep()));
            await upgraded.InitializeAsync(ct);
            AssertEqual("Changed by a person.", (await upgraded.PromptTemplates.ReadByNameAsync("executive.system", ct))!.Content);
            AssertEqual("Mine.", (await upgraded.PromptTemplates.ReadByNameAsync("executive.system.custom", ct))!.Content);
            AssertEqual("executive.system", (await upgraded.Employees.ReadByNameAsync(Constants.DefaultTenantId, "First", ct))!.PromptTemplateName);
            AssertEqual("executive.system.custom", (await upgraded.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Second", ct))!.PromptTemplateName);
        }

        private static async Task TrackedWorkAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("trackedwork", token: ct);
            Conversation conversation;
            TrackedWork kept;
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                conversation = await db.Conversations.CreateAsync(new Conversation { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Title = "Upgrade" }, ct);
                kept = await db.TrackedWork.CreateOrGetAsync(new TrackedWork { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, ConversationId = conversation.Id, EntityType = TrackedEntityTypeEnum.Voyage, EntityId = "vyg_kept", Title = "It's kept", Status = "InProgress" }, ct);
            }

            // Back to the shape before migration 202.
            if (isolated.Type == DatabaseTypeEnum.Postgresql)
            {
                await isolated.QueryStringsAsync("ALTER TABLE tracked_work ALTER COLUMN conversation_id SET NOT NULL", ct);
            }
            else
            {
                string table = (await isolated.QueryStringsAsync("SELECT sql FROM sqlite_master WHERE type = 'table' AND name = 'tracked_work'", ct))[0];
                string old = table.Replace("conversation_id TEXT,", "conversation_id TEXT NOT NULL,", StringComparison.Ordinal).Replace("\"tracked_work\"", "tracked_work_old", StringComparison.Ordinal);
                AssertTrue(old.Contains("conversation_id TEXT NOT NULL,", StringComparison.Ordinal) && old.Contains("tracked_work_old", StringComparison.Ordinal), old);
                await isolated.QueryStringsAsync(old, ct);
                await isolated.QueryStringsAsync("INSERT INTO tracked_work_old SELECT * FROM tracked_work", ct);
                await isolated.QueryStringsAsync("DROP TABLE tracked_work", ct);
                await isolated.QueryStringsAsync("ALTER TABLE tracked_work_old RENAME TO tracked_work", ct);
                foreach (string column in new[] { "employee_id", "lineage_id", "snapshot_json", "milestones_json" })
                    await isolated.QueryStringsAsync("ALTER TABLE tracked_work DROP COLUMN " + column, ct);
            }

            SchemaMigrationDefinition step = new SchemaMigrationDefinition(901, "Test tracked work").DataStep(new TrackedWorkDataStep());
            if (isolated.Type != DatabaseTypeEnum.Postgresql)
            {
                foreach (string column in new[] { "employee_id", "lineage_id", "snapshot_json", "milestones_json" })
                    step = step.AddColumn("tracked_work", new SchemaColumn(column, SchemaColumnTypeEnum.Text));
            }

            using DatabaseDriver upgraded = Driver(isolated, step);
            await upgraded.InitializeAsync(ct);
            TrackedWork after = (await upgraded.TrackedWork.ReadAsync(Constants.DefaultTenantId, kept.Id, ct))!;
            AssertEqual(kept.Id, after.Id);
            AssertEqual("It's kept", after.Title);
            AssertEqual("InProgress", after.Status);
            TrackedWork alone = await upgraded.TrackedWork.CreateOrGetAsync(new TrackedWork { Id = TrackedWork.IdFor("emp_alone", TrackedEntityTypeEnum.Mission, "msn_alone"), TenantId = Constants.DefaultTenantId, EmployeeId = "emp_alone", EntityType = TrackedEntityTypeEnum.Mission, EntityId = "msn_alone", Title = "Alone" }, ct);
            AssertEqual("emp_alone", (await upgraded.TrackedWork.ReadAsync(Constants.DefaultTenantId, alone.Id, ct))!.EmployeeId, "work without a conversation");
            await upgraded.Conversations.DeleteAsync(Constants.DefaultTenantId, Constants.DefaultUserId, conversation.Id, ct);
            AssertNull(await upgraded.TrackedWork.ReadAsync(Constants.DefaultTenantId, kept.Id, ct), "the rows of a conversation still go with it");
        }

        private static Task<Employee> CreateAsync(DatabaseDriver db, string name, string template, CancellationToken ct)
        {
            Employee employee = new Employee(name, template) { TenantId = Constants.DefaultTenantId, Duties = new List<DutyEnum> { DutyEnum.General } };
            return db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null, ct);
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, SchemaMigrationDefinition? further = null)
        {
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, Quiet());
            driver.SchemaPlan = new SchemaPlan(Array.Empty<SchemaRemoval>(), further == null ? Array.Empty<SchemaMigrationDefinition>() : new[] { further });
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
