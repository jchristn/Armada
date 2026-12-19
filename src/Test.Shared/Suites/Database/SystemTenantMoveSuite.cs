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
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Migration 210: what the 1.x API key created in ten_system moves to default. The case puts rows of both tenants into a
    /// migrated database, among them names that both have, and runs the step as a migration of its own, twice.
    /// </summary>
    public sealed class SystemTenantMoveSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.SystemTenantMove";
        private const string Sys = "ten_system";
        private const string Def = "default";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("records_move_to_default", "Every record of ten_system moves to default but the system identity; a name default has is renamed or an unused built-in copy removed; a second run changes nothing", TestTags.Positive, MoveAsync),
                Case("nothing_without_system_tenant", "A database without ten_system is left as it is", TestTags.Negative, NothingAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Upgrade of the 1.x API key's records (migration 210)", cases);
        }

        private static async Task MoveAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("systen", token: ct);
            Fleet fleet;
            Mission mission;
            Employee helper;
            Employee twinOfKey;
            Employee judgeCopy;
            Employee workerCopy;
            Employee twinTemplateUser;
            UserMaster mover;
            UserMaster lookalike;
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                await db.Tenants.CreateAsync(new TenantMetadata { Id = Sys, Name = "System", IsProtected = true }, ct);
                await db.Users.CreateAsync(new UserMaster { Id = Constants.SystemUserId, TenantId = Sys, Email = Constants.SystemUserEmail, IsAdmin = true }, ct);
                mover = await db.Users.CreateAsync(new UserMaster { TenantId = Sys, Email = "mover@example.invalid" }, ct);
                lookalike = await db.Users.CreateAsync(new UserMaster { TenantId = Sys, Email = "ADMIN@armada" }, ct);

                fleet = await db.Fleets.CreateAsync(new Fleet("key-fleet") { TenantId = Sys, UserId = Constants.SystemUserId }, ct);
                await db.Fleets.CreateAsync(new Fleet("shared-fleet") { TenantId = Def, UserId = Constants.DefaultUserId }, ct);
                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("key-vessel", "https://example.invalid/key.git") { TenantId = Sys, UserId = Constants.SystemUserId, FleetId = fleet.Id }, ct);

                await CreateAsync(db, Def, "Judge", "employee.judge", true, ct);
                await CreateAsync(db, Def, "Worker", "employee.worker", true, ct);
                await CreateAsync(db, Def, "Twin", "employee.worker", false, ct);
                await CreateAsync(db, Def, "Linter", "employee.linter", true, ct);
                await CreateAsync(db, Sys, "Linter", "employee.linter", true, ct);
                judgeCopy = await CreateAsync(db, Sys, "Judge", "employee.judge", true, ct);
                workerCopy = await CreateAsync(db, Sys, "Worker", "employee.worker", true, ct);
                twinOfKey = await CreateAsync(db, Sys, "Twin", "employee.worker", false, ct);
                helper = await CreateAsync(db, Sys, "Helper", "employee.worker", false, ct);

                await db.PromptTemplates.CreateAsync(new PromptTemplate("team.notes", "Notes of default.") { TenantId = Def }, ct);
                await db.PromptTemplates.CreateAsync(new PromptTemplate("team.notes", "Notes of the API key.") { TenantId = Sys }, ct);
                twinTemplateUser = await CreateAsync(db, Sys, "Writer", "team.notes", false, ct);
                await db.Pipelines.CreateAsync(new Pipeline("Twin") { TenantId = Def, Description = "of default", Stages = new List<PipelineStage> { new PipelineStage(1, "Worker") } }, ct);
                await db.Pipelines.CreateAsync(new Pipeline("Twin") { TenantId = Sys, Description = "of the API key", Stages = new List<PipelineStage> { new PipelineStage(1, "Worker") { EmployeeId = workerCopy.Id } } }, ct);

                mission = await db.Missions.CreateAsync(new Mission("Work of the key") { TenantId = Sys, UserId = Constants.SystemUserId, VesselId = vessel.Id, EmployeeId = judgeCopy.Id, EmployeeName = "Judge" }, ct);
            }

            string now = "'2026-12-18T00:00:00.000000Z'";
            foreach (string tenant in new[] { Def, Sys })
            {
                await isolated.QueryStringsAsync("INSERT INTO runtime_logins (id, tenant_id, name, runtime, host_key, mode, status, created_utc, last_update_utc) VALUES ('rlg_" + tenant + "', '" + tenant + "', 'work', 'ClaudeCode', 'admiral', 'HostDefault', 'Unknown', " + now + ", " + now + ")", ct);
                await isolated.QueryStringsAsync("INSERT INTO usage_latest_state (id, tenant_id, host_id, runtime, account_key, last_update_utc) VALUES ('uls_" + tenant + "', '" + tenant + "', 'admiral', 'ClaudeCode', 'acct', " + now + ")", ct);
            }

            foreach (string[] owner in new[] { new[] { "system", Constants.SystemUserId }, new[] { "mover", mover.Id } })
            {
                await isolated.QueryStringsAsync("INSERT INTO credentials (id, tenant_id, user_id, name, bearer_token, token_hash, created_utc, last_update_utc) VALUES ('crd_" + owner[0] + "', '" + Sys + "', '"
                    + owner[1] + "', '" + owner[0] + "', 'token-of-" + owner[0] + "', 'hash-of-" + owner[0] + "', " + now + ", " + now + ")", ct);
            }

            await isolated.QueryStringsAsync("INSERT INTO usage_latest_state (id, tenant_id, host_id, runtime, account_key, last_update_utc) VALUES ('uls_other', '" + Sys + "', 'admiral', 'ClaudeCode', 'other', " + now + ")", ct);
            await isolated.QueryStringsAsync("INSERT INTO tenant_entitlements (tenant_id, plan_name, last_update_utc) VALUES ('" + Sys + "', 'system', " + now + ")", ct);

            for (int run = 0; run < 2; run++)
            {
                using DatabaseDriver db = Driver(isolated, new SchemaMigrationDefinition(901 + run, "Test move").DataStep(new SystemTenantMoveStep()));
                await db.InitializeAsync(ct);
                string where = isolated.Type + " run " + run + ": ";

                // What moved, with its owner.
                Fleet movedFleet = (await db.Fleets.ReadAsync(fleet.Id, ct))!;
                AssertEqual(Def, movedFleet.TenantId, where + "fleet");
                AssertEqual(Constants.SystemUserId, movedFleet.UserId, where + "owner kept");
                AssertEqual(Def, (await db.Missions.ReadAsync(mission.Id, ct))!.TenantId, where + "mission");
                AssertEqual("Helper", (await db.Employees.ReadByNameAsync(Def, "Helper", ct))!.Name, where + "a name default does not have stays");
                AssertEqual(helper.Id, (await db.Employees.ReadByNameAsync(Def, "Helper", ct))!.Id, where + "same employee");
                AssertEqual(Def, (await db.Users.ReadByIdAsync(mover.Id, ct))!.TenantId, where + "a person moves");
                AssertEqual(Def, Single(await isolated.QueryStringsAsync("SELECT tenant_id FROM credentials WHERE token_hash = 'hash-of-mover'", ct)), where + "with the token");

                // What stays: the system identity, its token, the tenant's limits, a person whose email default has.
                AssertEqual(Sys, (await db.Users.ReadByIdAsync(Constants.SystemUserId, ct))!.TenantId, where + "system@armada stays");
                AssertEqual(Sys, Single(await isolated.QueryStringsAsync("SELECT tenant_id FROM credentials WHERE token_hash = 'hash-of-system'", ct)), where + "and its token");
                AssertEqual(Sys, Single(await isolated.QueryStringsAsync("SELECT tenant_id FROM tenant_entitlements WHERE tenant_id = '" + Sys + "'", ct)), where + "the limits of ten_system");
                AssertEqual(Sys, (await db.Users.ReadByIdAsync(lookalike.Id, ct))!.TenantId, where + "an email default has stays");

                // Names default has.
                AssertEqual("Twin (system)", (await db.Employees.ReadAsync(twinOfKey.Id, ct))!.Name, where + "custom employee renamed");
                AssertEqual("Twin", (await db.Employees.ReadByNameAsync(Def, "Twin", ct))!.Name, where + "default keeps its own");
                Employee judge = (await db.Employees.ReadAsync(judgeCopy.Id, ct))!;
                AssertEqual("Judge (system)", judge.Name, where + "a used built-in copy is renamed");
                AssertEqual(Def, judge.TenantId, where + "and moved");
                AssertFalse(judge.IsBuiltIn, where + "and no longer built in");
                AssertEqual("Judge (system)", (await db.Missions.ReadAsync(mission.Id, ct))!.EmployeeName, where + "the mission names it");
                AssertEqual("Worker (system)", (await db.Employees.ReadAsync(workerCopy.Id, ct))!.Name, where + "a copy a pipeline uses is kept");
                AssertEqual("of the API key", (await db.Pipelines.ReadByNameAsync(Def, "Twin (system)", ct))!.Description, where + "pipeline renamed");
                AssertEqual("of default", (await db.Pipelines.ReadByNameAsync(Def, "Twin", ct))!.Description, where + "pipeline of default kept");
                AssertEqual("Notes of the API key.", (await db.PromptTemplates.ReadByNameAsync(Def, "team.notes.system", ct))!.Content, where + "template renamed");
                Employee writer = (await db.Employees.ReadAsync(twinTemplateUser.Id, ct))!;
                AssertEqual("team.notes.system", writer.PromptTemplateName, where + "its employee follows");
                EmployeeRevision revision = (await db.EmployeeRevisions.ReadByNumberAsync(Def, writer.Id, 1, ct))!;
                AssertEqual("team.notes.system", revision.Definition.PromptTemplateName, where + "and its revision");
                AssertEqual(revision.Definition.ComputeHash(), revision.ContentHash, where + "with its hash");
                AssertEqual("work (system)", Single(await isolated.QueryStringsAsync("SELECT name FROM runtime_logins WHERE id = 'rlg_" + Sys + "'", ct)), where + "login renamed");
                AssertEqual(Def, Single(await isolated.QueryStringsAsync("SELECT tenant_id FROM runtime_logins WHERE id = 'rlg_" + Sys + "'", ct)), where + "and moved");
                AssertEqual(Sys, Single(await isolated.QueryStringsAsync("SELECT tenant_id FROM usage_latest_state WHERE id = 'uls_" + Sys + "'", ct)), where + "a row whose key default has stays");
                AssertEqual(Def, Single(await isolated.QueryStringsAsync("SELECT tenant_id FROM usage_latest_state WHERE id = 'uls_other'", ct)), where + "one whose key it has not moves");

                // An unused copy of a built-in employee that default has is gone. Only the one default had.
                AssertEqual("0", Single(await isolated.QueryStringsAsync("SELECT COUNT(*) FROM employees WHERE tenant_id = '" + Sys + "'", ct)), where + "no employee is left in ten_system");
                AssertEqual("1", Single(await isolated.QueryStringsAsync("SELECT COUNT(*) FROM employees WHERE name = 'Judge'", ct)), where + "one Judge");
                AssertEqual(Def, Single(await isolated.QueryStringsAsync("SELECT tenant_id FROM employees WHERE name LIKE 'Linter%'", ct)), where + "the Linter of default and no copy");

                UpgradeReport? report = await db.UpgradeReports.ReadLatestAsync(ct);
                AssertNotNull(report, where + "the report");
                List<UpgradeFinding> found = report!.Detail.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.SystemTenantMoved).ToList();
                foreach (string subject in new[] { "employee Twin", "employee Judge", "employee Worker", "built-in employees", "pipeline Twin", "prompt template team.notes", "runtime login work", "users", "usage_latest_state" })
                    AssertEqual(1, found.Count(f => f.Subject == subject), where + subject + " is reported once; found: " + string.Join("; ", found.Select(f => f.Subject)));
                AssertEqual(UpgradeFindingSeverityEnum.Info, found.Single(f => f.Subject == "built-in employees").Severity, where + "a removed copy needs nothing");
            }
        }

        private static async Task NothingAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("systennone", token: ct);
            Fleet fleet;
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                fleet = await db.Fleets.CreateAsync(new Fleet("alone") { TenantId = Def, UserId = Constants.DefaultUserId }, ct);
            }

            using DatabaseDriver upgraded = Driver(isolated, new SchemaMigrationDefinition(901, "Test move").DataStep(new SystemTenantMoveStep()));
            await upgraded.InitializeAsync(ct);
            AssertEqual(Def, (await upgraded.Fleets.ReadAsync(fleet.Id, ct))!.TenantId);
            AssertNull(await upgraded.UpgradeReports.ReadLatestAsync(ct), "a new database gets no report");
        }

        private static async Task<Employee> CreateAsync(DatabaseDriver db, string tenant, string name, string template, bool builtIn, CancellationToken ct)
        {
            Employee employee = new Employee(name, template) { TenantId = tenant, IsBuiltIn = builtIn, Duties = new List<DutyEnum> { DutyEnum.General } };
            return await db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null, ct);
        }

        private static string Single(List<string> values)
        {
            AssertEqual(1, values.Count, "one row: " + string.Join(", ", values));
            return values[0];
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
