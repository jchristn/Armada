namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.5 to AG-1.7: the upgrade to 2.0 makes one employee per persona, fills every reference, turns allowed personas into
    /// duties and Mux directories into logins, drops the old tables once the removal list names them, and leaves one report.
    /// Each case fills a database on the configured provider, puts its ledger back to version 155 and upgrades it.
    /// </summary>
    public sealed class UpgradeMoveSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.UpgradeMove";
        private const string _Tenant = "ten_upgrade";
        private static readonly SchemaPlan _Everything = new SchemaPlan(SchemaRemovals.All);

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("personas_become_employees", "Each persona becomes one employee with its definition, duty and first revision, every reference has its id, and the whole removal list is dropped", TestTags.Positive, MoveAsync),
                Case("second_run_changes_nothing", "Running the steps again makes no employee, changes no row and writes no second report", TestTags.Positive, RerunAsync),
                Case("personas_without_a_tenant", "A persona without a tenant goes to the default tenant, under a free name when its own is taken", TestTags.Positive, NoTenantAsync),
                Case("custom_persona_keeps_its_template_duty", "A custom persona built on a built-in template becomes an employee with that template's duty, and so do its stages, missions, captain restrictions and overrides", TestTags.Positive, TemplateDutyAsync),
                Case("captain_restrictions", "Allowed personas become duties, never an empty list, and what widens is reported", TestTags.Positive, RestrictionsAsync),
                Case("captain_delete_clears_duties", "Deleting a captain clears its duties, and a delete that finds no captain clears none", TestTags.Positive, CaptainDeleteAsync),
                Case("mux_directories", "Mux directories become logins by tenant, host and directory, and one that is too long is reported and kept", TestTags.Positive, MuxAsync),
                Case("auto_approve", "The auto-approve switches of captains and vessels become policies and rules, each with a line in the report, and a second run adds nothing", TestTags.Positive, AutoApproveAsync),
                Case("mismatch_stops_the_upgrade", "A mismatch stops the start, drops nothing and is stored in the report, and the next start finishes the same report", TestTags.Negative, MismatchAsync),
                Case("check_changes_nothing", "The upgrade check finds what the upgrade then does, names blockers and changes nothing", TestTags.Positive, CheckAsync),
                Case("report_lists_are_capped", "A report of a large installation keeps the blockers first and counts what it leaves out", TestTags.Positive, CappedAsync),
                Case("new_database_has_no_report", "A new database gets no upgrade report", TestTags.Positive, NewDatabaseAsync),
                Case("retired_settings_are_found", "Retired keys are found in the text of a settings file, also in objects, and broken text is ignored", TestTags.Positive, SettingsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "The data move of the upgrade to 2.0 (AG-1.5 to AG-1.7)", cases);
        }

        private static Task CappedAsync(CancellationToken ct)
        {
            UpgradeReportDetail detail = new UpgradeReportDetail();
            for (int i = 0; i < CollectionLimits.MaxRequestItems + 5; i++)
                detail.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.NameNotResolved, UpgradeFindingSeverityEnum.Info, "name " + i, "not found"));
            detail.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Backup, UpgradeFindingSeverityEnum.Blocker, "backup", "confirm it"));
            UpgradeReportBounds.Apply(detail);
            AssertEqual(CollectionLimits.MaxRequestItems, detail.Findings.Count, "the limit");
            AssertEqual("backup", detail.Findings[0].Subject, "the blocker is first");
            AssertEqual(6L, detail.Counts.Single(c => c.Name == "findings not listed").Count, "what is left out");
            UpgradeReportBounds.Apply(detail);
            AssertEqual(1, detail.Counts.Count, "a second pass changes nothing");
            return Task.CompletedTask;
        }

        private static async Task MoveAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("move", ct);
            List<string> before = await PersonaRowsAsync(db, ct);
            List<string> priorities = await db.QueryStringsAsync("SELECT COUNT(*) FROM persona_captain_priorities", ct);
            ArmadaSettings settings = Settings(db);
            using DatabaseDriver driver = Driver(db, _Everything);
            MigrationBackupResult result = await Service(settings).MigrateAsync(driver, ct);
            AssertTrue(result.IsUpgradeTo20, "the upgrade to 2.0");

            AssertEqual(string.Join("\n", before).Replace("|persona.", "|employee.", StringComparison.Ordinal), string.Join("\n", await EmployeeRowsAsync(db, ct)), "employees against personas");
            AssertEqual(priorities[0], (await db.QueryStringsAsync("SELECT COUNT(*) FROM employee_captain_priorities", ct))[0], "priorities");
            Employee reviewer = (await driver.Employees.ReadByNameAsync(_Tenant, "Reviewer", ct))!;
            AssertEqual(DutyEnum.General, reviewer.Duties.Single(), "duty of an own persona");
            AssertEqual("cpt_first", reviewer.CaptainPriorities[0].CaptainId, "priority order");
            AssertEqual(CaptainTierEnum.Premium, reviewer.CaptainPriorities[1].MinimumTier, "second priority");
            AssertEqual("m-large", reviewer.Ladder.Single().Model, "ladder");
            AssertEqual(45, reviewer.StageBudgetMinutes, "budget");
            AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, reviewer.OverrunAction, "a renamed value");
            AssertEqual(DutyEnum.Judge, (await driver.Pipelines.ReadByNameAsync("Upgrade", ct))!.Stages[1].Duty, "the stage reads back");
            AssertNull(reviewer.ParentEmployeeId, "the seeding places it");
            EmployeeRevision revision = (await driver.EmployeeRevisions.ReadAsync(_Tenant, reviewer.CurrentRevisionId!, ct))!;
            AssertEqual(EmployeeRevisionOriginEnum.Upgrade, revision.Origin, "origin");
            AssertEqual(EmployeeRevisionStateEnum.Active, revision.State, "state");
            AssertEqual(EmployeeDefinition.From(reviewer).ComputeHash(), revision.ContentHash, "the revision is the definition");
            AssertEqual(EmployeeStatusEnum.Retired, (await driver.Employees.ReadByNameAsync(_Tenant, "Old Hand", ct))!.Status, "an inactive persona is retired");

            AssertEqual("Reviewer|" + reviewer.Id + ";nobody|;reviewer|" + reviewer.Id, string.Join(";", await db.QueryStringsAsync("SELECT employee_name || '|' || COALESCE(employee_id, '') FROM missions WHERE tenant_id = '" + _Tenant + "' ORDER BY id", ct)), "missions");
            AssertEqual("Judge|Judge|1;Reviewer|General|1", string.Join(";", await db.QueryStringsAsync("SELECT employee_name || '|' || duty || '|' || CASE WHEN employee_id IS NULL THEN 0 ELSE 1 END FROM pipeline_stages WHERE pipeline_id = 'ppl_upgrade' ORDER BY employee_name", ct)), "stages");
            AssertEqual("*|0;Reviewer|1", string.Join(";", await db.QueryStringsAsync("SELECT employee_name || '|' || CASE WHEN employee_id IS NULL THEN 0 ELSE 1 END FROM voyage_captain_assignments WHERE voyage_id = 'vyg_upgrade' ORDER BY assignment_order", ct)), "assignments");
            string overrides = (await db.QueryStringsAsync("SELECT employee_overrides_json FROM project_profiles WHERE id = 'ppf_upgrade'", ct))[0];
            AssertContains(reviewer.Id, overrides, "override has the employee");
            AssertContains("\"Duty\":\"General\"", overrides, "override has the duty");
            AssertContains("Be strict", overrides, "override keeps its text");

            Employee added = (await driver.Employees.ReadByNameAsync("ten_other", "Twin", ct))!;
            AssertTrue(added.IsBuiltIn && added.Id != "emp_twin_b", "every tenant has the built-in employees");
            AssertNull(added.StageBudgetMinutes, "without the routing and limits 1.x did not apply there");
            AssertEqual("ten_other", string.Join(",", await db.QueryStringsAsync("SELECT DISTINCT tenant_id FROM employee_revisions WHERE employee_id = '" + added.Id + "'", ct)), "and their revision");

            List<string> left = await db.SnapshotSchemaAsync(ct);
            foreach (string gone in new[] { "personas.", "persona_captain_priorities.", "persona_escalation_rungs.", "captains.allowed_personas:", "captains.preferred_persona:", "voyages.auto_push:", "voyages.captain_overrides_json:" })
                AssertFalse(left.Any(line => line.StartsWith(gone, StringComparison.Ordinal)), gone + " is dropped");

            UpgradeReport report = (await driver.UpgradeReports.ReadLatestAsync(ct))!;
            AssertEqual(UpgradeReportStatusEnum.Completed, report.Status, "report");
            AssertEqual(155, report.FromSchemaVersion, "from");
            AssertEqual("1.8.0", report.FromProductVersion, "release");
            AssertEqual(driver.GetLatestSchemaVersion(), report.ToSchemaVersion, "to");
            AssertEqual(before.Count, report.Detail.Employees.Count, "every persona is in the report");
            AssertTrue(report.Detail.Dropped.Contains("table personas"), "the drops are in the report");
            UpgradeFinding unresolved = report.Detail.Findings.Single(f => f.Kind == UpgradeFindingKindEnum.NameNotResolved && f.Subject.StartsWith("missions", StringComparison.Ordinal));
            AssertEqual(1L, unresolved.Count, "one mission names nobody");
            if (db.Type == DatabaseTypeEnum.Sqlite) AssertTrue(report.Detail.ClearTextFiles.Contains(result.BackupDirectory!), "the backup is named");
        }

        private static async Task RerunAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("rerun", ct);
            ArmadaSettings settings = Settings(db);
            using DatabaseDriver driver = Driver(db, new SchemaPlan(Array.Empty<SchemaRemoval>()));
            await Service(settings).MigrateAsync(driver, ct);
            string first = await StateAsync(db, ct);
            AssertTrue((await db.QueryStringsAsync("SELECT id FROM personas", ct)).Count > 0, "a list without them keeps the persona tables");
            await driver.ReplayMigrationsAsync(ct);
            AssertEqual(first, await StateAsync(db, ct), "nothing changed");
            AssertEqual(1L, await db.CountAsync("upgrade_reports", ct), "one report");

            using DatabaseDriver later = Driver(db, _Everything);
            await later.InitializeAsync(ct);
            await later.ReplayMigrationsAsync(ct);
            AssertEqual(first, await StateAsync(db, ct), "nor without the persona tables");
        }

        private static async Task NoTenantAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("notenant", ct);
            await ExecuteAsync(db, "UPDATE personas SET tenant_id = 'default', name = 'Twin' WHERE id = 'prs_twin_a'", ct);
            using DatabaseDriver driver = Driver(db, _Everything);
            await Service(Settings(db)).MigrateAsync(driver, ct);
            AssertEqual("emp_twin_a", (await driver.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Twin", ct))!.Id, "the tenant's own keeps the name");
            AssertEqual("emp_twin_b", (await driver.Employees.ReadByNameAsync(Constants.DefaultTenantId, "Twin (2)", ct))!.Id, "the other gets a free one");
            UpgradeReport report = (await driver.UpgradeReports.ReadLatestAsync(ct))!;
            AssertTrue(report.Detail.Findings.Any(f => f.Kind == UpgradeFindingKindEnum.PersonaRenamed && f.Subject == "prs_twin_b"), "reported");
        }

        private static async Task TemplateDutyAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("template", ct, async (IsolatedTestDatabase seeded, DatabaseDriver driver) =>
            {
                await PersonaAsync(seeded, "prs_subscription", _Tenant, "Subscription Worker", "persona.worker", false, true, null, ct);
                await PersonaAsync(seeded, "prs_planner", _Tenant, "Lead Planner", "persona.architect", false, true, null, ct);
                await CaptainAsync(seeded, driver, "builder", "[\"Subscription Worker\"]", null, ct);
                await driver.Missions.CreateAsync(new Mission("four", "d") { Id = "msn_4", TenantId = _Tenant, EmployeeName = "Subscription Worker" }, ct);
                Pipeline pipeline = new Pipeline("Spread") { Id = "ppl_spread", TenantId = _Tenant };
                pipeline.Stages.Add(new PipelineStage(1, "Lead Planner"));
                pipeline.Stages.Add(new PipelineStage(2, "Subscription Worker"));
                await driver.Pipelines.CreateAsync(pipeline, ct);
                ProjectProfile profile = new ProjectProfile { Id = "ppf_spread", TenantId = _Tenant, Name = "Spread" };
                await driver.ProjectProfiles.CreateAsync(profile, ct);
                await ExecuteAsync(seeded, "UPDATE project_profiles SET employee_overrides_json = '[{\"PersonaName\":\"Subscription Worker\",\"Enabled\":true}]' WHERE id = 'ppf_spread'", ct);
            });
            using DatabaseDriver upgraded = Driver(db, _Everything);
            await Service(Settings(db)).MigrateAsync(upgraded, ct);

            AssertEqual(DutyEnum.Build, (await upgraded.Employees.ReadByNameAsync(_Tenant, "Subscription Worker", ct))!.Duties.Single(), "built on the worker template");
            AssertEqual(DutyEnum.Plan, (await upgraded.Employees.ReadByNameAsync(_Tenant, "Lead Planner", ct))!.Duties.Single(), "built on the architect template");
            AssertEqual(DutyEnum.General, (await upgraded.Employees.ReadByNameAsync(_Tenant, "Reviewer", ct))!.Duties.Single(), "an own template keeps General");
            AssertEqual("Lead Planner|Plan;Subscription Worker|Build", string.Join(";", await db.QueryStringsAsync("SELECT employee_name || '|' || duty FROM pipeline_stages WHERE pipeline_id = 'ppl_spread' ORDER BY stage_order", ct)), "stages");
            AssertEqual("Build", (await db.QueryStringsAsync("SELECT duty FROM missions WHERE id = 'msn_4'", ct))[0], "mission");
            AssertEqual("Build", string.Join(",", await db.QueryStringsAsync("SELECT duty FROM captain_allowed_duties WHERE captain_id = 'cpt_builder'", ct)), "captain restriction");
            AssertContains("\"Duty\":\"Build\"", (await db.QueryStringsAsync("SELECT employee_overrides_json FROM project_profiles WHERE id = 'ppf_spread'", ct))[0], "override");
            List<UpgradeFinding> findings = (await upgraded.UpgradeReports.ReadLatestAsync(ct))!.Detail.Findings;
            AssertFalse(findings.Any(f => f.Kind == UpgradeFindingKindEnum.CaptainRestriction && f.Subject == "builder"), "the restriction is kept exactly");
        }

        private static async Task RestrictionsAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("restrict", ct);
            using DatabaseDriver driver = Driver(db, _Everything);
            await Service(Settings(db)).MigrateAsync(driver, ct);
            AssertEqual("cpt_broken|General;cpt_empty|General;cpt_first|General;cpt_judge|Judge", string.Join(";", await db.QueryStringsAsync("SELECT captain_id || '|' || duty FROM captain_allowed_duties ORDER BY captain_id, duty", ct)), "duties");
            List<UpgradeFinding> findings = (await driver.UpgradeReports.ReadLatestAsync(ct))!.Detail.Findings;
            AssertEqual("broken,empty,first", string.Join(",", findings.Where(f => f.Kind == UpgradeFindingKindEnum.CaptainRestriction).Select(f => f.Subject).OrderBy(s => s, StringComparer.Ordinal)), "judge is exact, the others are reported");
            AssertContains("Old Hand", findings.Single(f => f.Subject == "first" && f.Kind == UpgradeFindingKindEnum.CaptainRestriction).Message, "names what it gained");
            AssertContains(": judge. 2.0", findings.Single(f => f.Kind == UpgradeFindingKindEnum.CaptainPreference).Message, "the preference is reported once for the employee, with its captains");
        }

        private static async Task CaptainDeleteAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("captaindelete", ct);
            using DatabaseDriver driver = Driver(db, SchemaPlan.Shipped);
            await Service(Settings(db)).MigrateAsync(driver, ct);
            await driver.Captains.DeleteAsync("ten_other", "cpt_judge", ct);
            AssertEqual("1", (await db.QueryStringsAsync("SELECT COUNT(*) FROM captain_allowed_duties WHERE captain_id = 'cpt_judge'", ct))[0], "another tenant's delete clears nothing");
            await driver.Captains.DeleteAsync(_Tenant, "cpt_judge", ct);
            await driver.Captains.DeleteAsync("cpt_empty", ct);
            AssertEqual("cpt_broken,cpt_first", string.Join(",", await db.QueryStringsAsync("SELECT captain_id FROM captain_allowed_duties ORDER BY captain_id", ct)), "cleared with the captain");
        }

        private static async Task MuxAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("mux", ct);
            using (DatabaseDriver seed = Driver(db, new SchemaPlan(Array.Empty<SchemaRemoval>())))
            {
                RuntimeLogin hostDefault = await seed.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = _Tenant, Name = "Host", Runtime = AgentRuntimeEnum.Mux, Mode = RuntimeLoginModeEnum.HostDefault }, ct);
                RuntimeLogin own = await seed.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = _Tenant, Name = "Own", Runtime = AgentRuntimeEnum.Mux, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = "/srv/own" }, ct);
                await MuxCaptainAsync(db, "cpt_a1", null, "{\"endpoint\":\"e\",\"configDirectory\":\" /srv/a \"}", ct);
                await MuxCaptainAsync(db, "cpt_a2", null, "{\"ConfigDirectory\":\"/srv/a\"}", ct);
                await MuxCaptainAsync(db, "cpt_default", hostDefault.Id, "{\"configDirectory\":\"/srv/b\"}", ct);
                await MuxCaptainAsync(db, "cpt_long", null, "{\"configDirectory\":\"/" + new string('x', 1030) + "\"}", ct);
                await MuxCaptainAsync(db, "cpt_other", own.Id, "{\"configDirectory\":\"/srv/c\"}", ct);
                await MuxCaptainAsync(db, "cpt_reuse", null, "{\"configDirectory\":\"/srv/own\"}", ct);
            }

            AssertEqual(1L, long.Parse((await db.QueryStringsAsync("SELECT COUNT(*) FROM captains WHERE id = 'cpt_a1'", ct))[0]), "seeded");
            using DatabaseDriver driver = Driver(db, _Everything);
            await Service(Settings(db)).MigrateAsync(driver, ct);
            AssertEqual("cpt_a1|/srv/a;cpt_a2|/srv/a;cpt_default|/srv/b;cpt_long|;cpt_other|/srv/own;cpt_reuse|/srv/own",
                string.Join(";", await db.QueryStringsAsync("SELECT c.id || '|' || COALESCE(l.config_directory, '') FROM captains c LEFT JOIN runtime_logins l ON l.id = c.login_id WHERE c.runtime = 'Mux' ORDER BY c.id", ct)), "bindings");
            AssertEqual("4", (await db.QueryStringsAsync("SELECT COUNT(*) FROM runtime_logins", ct))[0], "a login per new directory");
            AssertEqual("cpt_long", string.Join(",", await db.QueryStringsAsync("SELECT id FROM captains WHERE LOWER(runtime_options_json) LIKE '%configdirectory%'", ct)), "only the long one keeps the option, so its launch is refused");
            AssertEqual("{\"endpoint\":\"e\"}", (await db.QueryStringsAsync("SELECT runtime_options_json FROM captains WHERE id = 'cpt_a1'", ct))[0], "the rest of the options stays");
            List<string> reported = (await driver.UpgradeReports.ReadLatestAsync(ct))!.Detail.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.MuxDirectory).Select(f => f.Subject).OrderBy(s => s, StringComparer.Ordinal).ToList();
            AssertEqual("cpt_default,cpt_long,cpt_other", string.Join(",", reported), "reported");
        }

        private static async Task AutoApproveAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("autoapprove", ct);
            bool postgresql = db.Type == DatabaseTypeEnum.Postgresql;
            using (DatabaseDriver seed = Driver(db, new SchemaPlan(Array.Empty<SchemaRemoval>())))
            {
                foreach (string name in new[] { "on", "off", "word", "kept", "silent" })
                {
                    string options = name == "silent" ? "{\"promptVariant\":\"Lean\"}" : "{\"promptVariant\":\"Lean\",\"AutoApprove\":" + (name == "off" ? "false" : name == "word" ? "\"yes\"" : "true") + "}";
                    await ExecuteAsync(db, "INSERT INTO captains (id, tenant_id, name, runtime, state, runtime_options_json, created_utc, last_update_utc) VALUES ('cpt_aa_" + name + "', '" + _Tenant + "', 'aa " + name + "', 'ClaudeCode', 'Idle', '" + options
                        + "', '2026-01-01 00:00:00', '2026-01-01 00:00:00')", ct);
                }

                await ExecuteAsync(db, "UPDATE captains SET cli_permission_policy = 'ApproveInArmada' WHERE id = 'cpt_aa_kept'", ct);
                foreach (string id in new[] { "vsl_off", "vsl_unset" }) await seed.Vessels.CreateAsync(new Vessel(id, "https://example.com/" + id + ".git") { Id = id, TenantId = _Tenant }, ct);
                await ExecuteAsync(db, "UPDATE vessels SET auto_approve = " + (postgresql ? "FALSE" : "0") + " WHERE id = 'vsl_off'", ct);
            }

            using DatabaseDriver driver = Driver(db, _Everything);
            await Service(Settings(db)).MigrateAsync(driver, ct);
            const string policies = "SELECT id || '|' || COALESCE(cli_permission_policy, '') || '|' || COALESCE(runtime_options_json, '') FROM captains WHERE id LIKE 'cpt_aa_%' ORDER BY id";
            const string lean = "{\"promptVariant\":\"Lean\"}";
            AssertEqual("cpt_aa_kept|ApproveInArmada|" + lean + ";cpt_aa_off|Refuse|" + lean + ";cpt_aa_on|Bypass|" + lean + ";cpt_aa_silent||" + lean + ";cpt_aa_word||" + lean, string.Join(";", await db.QueryStringsAsync(policies, ct)), "a policy the captain had stays");
            const string rules = "SELECT vessel_id || '|' || scope || '|' || action || '|' || pattern || '|' || tenant_id FROM cli_permission_rules ORDER BY vessel_id";
            string made = "vsl_off|Vessel|Deny|*|" + _Tenant + ";vsl_upgrade|Vessel|Allow|*|" + _Tenant;
            AssertEqual(made, string.Join(";", await db.QueryStringsAsync(rules, ct)), "a rule per switch that was set");
            AssertFalse((await db.SnapshotSchemaAsync(ct)).Any(line => line.StartsWith("vessels.auto_approve:", StringComparison.Ordinal)), "the column is dropped");
            AssertEqual("captain aa off,captain aa on,vessel upgrade-vessel,vessel vsl_off", string.Join(",", (await driver.UpgradeReports.ReadLatestAsync(ct))!.Detail.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.AutoApprove).Select(f => f.Subject).OrderBy(s => s, StringComparer.Ordinal)), "reported");
            AssertTrue(CliPermissionPolicyResolver.DeniesEveryTool(await driver.CliPermissionRules.EnumerateApplicableAsync(_Tenant, "cpt_aa_on", "vsl_off", null, ct)), "the rule holds a captain that bypasses, as the switch did");

            await driver.ReplayMigrationsAsync(ct);
            AssertEqual(made, string.Join(";", await db.QueryStringsAsync(rules, ct)), "no second rule");
        }

        private static async Task MismatchAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("mismatch", ct);
            ArmadaSettings settings = Settings(db);
            using (DatabaseDriver driver = Driver(db, new SchemaPlan(Array.Empty<SchemaRemoval>()))) await Service(settings).MigrateAsync(driver, ct);
            await ExecuteAsync(db, "UPDATE employees SET stage_budget_minutes = 7 WHERE id = 'emp_reviewer'", ct);
            await ExecuteAsync(db, "UPDATE missions SET employee_id = NULL WHERE id = 'msn_1'", ct);
            await ExecuteAsync(db, "DELETE FROM captain_allowed_duties WHERE captain_id = 'cpt_empty'", ct);

            using (DatabaseDriver driver = Driver(db, _Everything))
            {
                await AssertThrowsAsync<SchemaVerificationException>(() => Service(settings).MigrateAsync(driver, ct), "stopped").ConfigureAwait(false);
                UpgradeReport failed = (await driver.UpgradeReports.ReadLatestAsync(ct))!;
                AssertEqual(UpgradeReportStatusEnum.Failed, failed.Status, "stored as failed");
                AssertEqual(3, failed.Detail.Mismatches.Count, "every mismatch: " + string.Join("; ", failed.Detail.Mismatches));
                AssertTrue(failed.Detail.Mismatches.Any(m => m.Contains("the definition", StringComparison.Ordinal)), "names the difference");
                AssertTrue((await db.QueryStringsAsync("SELECT id FROM personas", ct)).Count > 0, "nothing dropped");
            }

            await ExecuteAsync(db, "UPDATE employees SET stage_budget_minutes = 45 WHERE id = 'emp_reviewer'", ct);
            await ExecuteAsync(db, "UPDATE missions SET employee_id = 'emp_reviewer' WHERE id = 'msn_1'", ct);
            await ExecuteAsync(db, "INSERT INTO captain_allowed_duties (captain_id, duty) VALUES ('cpt_empty', 'General')", ct);
            using DatabaseDriver last = Driver(db, _Everything);
            await Service(settings).MigrateAsync(last, ct);
            UpgradeReport done = (await last.UpgradeReports.ReadLatestAsync(ct))!;
            AssertEqual(UpgradeReportStatusEnum.Completed, done.Status, "finished");
            AssertEqual(0, done.Detail.Mismatches.Count, "no mismatch left");
            AssertNull(done.FailureReason, "no reason left");
        }

        private static async Task CheckAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await SeededAsync("check", ct);
            ArmadaSettings settings = Settings(db);
            settings.Database.ConfirmedBackupForSchemaVersion = 0;
            File.WriteAllText(settings.SettingsFilePath!, "{\"idleCaptainTimeoutSeconds\":5,\"maxEscalations\":3,\"gitHubToken\":null,\"remoteControl\":{\"password\":\"armadaadmin\"},\"push\":{\"expoAccessToken\":\"mine\"}}");
            string state = string.Join("\n", await db.SnapshotSchemaAsync(ct)) + string.Join("\n", await PersonaRowsAsync(db, ct));
            string files = string.Join("\n", Directory.GetFileSystemEntries(settings.DataDirectory).OrderBy(f => f, StringComparer.Ordinal));
            using DatabaseDriver driver = Driver(db, _Everything);
            UpgradeCheckReport check = await new UpgradeCheckService(settings, name => name == "KUBERNETES_SERVICE_HOST" ? "10.0.0.1" : null).CheckAsync(driver, ct);
            AssertEqual(state, string.Join("\n", await db.SnapshotSchemaAsync(ct)) + string.Join("\n", await PersonaRowsAsync(db, ct)), "the database is unchanged");
            AssertEqual(files, string.Join("\n", Directory.GetFileSystemEntries(settings.DataDirectory).OrderBy(f => f, StringComparer.Ordinal)), "no file is added");

            AssertTrue(check.UpgradePending, "pending");
            AssertEqual(db.Type == DatabaseTypeEnum.Postgresql ? "Backup" : "", string.Join(",", check.Blockers().Select(b => b.Kind)), "only a server database needs a confirmation");
            AssertTrue(check.Drops.Contains("table personas"), "drops");
            foreach (UpgradeFindingKindEnum kind in new[] { UpgradeFindingKindEnum.NameNotResolved, UpgradeFindingKindEnum.CaptainRestriction, UpgradeFindingKindEnum.CaptainPreference, UpgradeFindingKindEnum.Setting, UpgradeFindingKindEnum.SettingsTemplate, UpgradeFindingKindEnum.AutoApprove, UpgradeFindingKindEnum.DefaultCredential, UpgradeFindingKindEnum.Client })
                AssertTrue(check.Findings.Any(f => f.Kind == kind), kind + " is reported");
            AssertEqual("idleCaptainTimeoutSeconds,push.expoAccessToken,settings.json", string.Join(",", check.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.Setting).Select(f => f.Subject).OrderBy(s => s, StringComparer.Ordinal)), "only settings that hold something, and no shipped default");
            AssertContains("armada login --code", check.Findings.First(f => f.Subject == Constants.DefaultUserEmail).Message, "how to sign in after the upgrade");
            string text = string.Join("\n", UpgradeCheckText.Lines(check));
            AssertContains("personas to become employees", text, "printed");
            AssertContains("settings.json: The first start gives the settings that have a new name", text, "renamed by the first start");
            AssertFalse(text.Contains("ignores the setting maxEscalations", StringComparison.Ordinal), "so nobody is asked to rename it");

            settings.Database.ConfirmedBackupForSchemaVersion = driver.GetLatestSchemaVersion();
            await Service(settings).MigrateAsync(driver, ct);
            UpgradeReport report = (await driver.UpgradeReports.ReadLatestAsync(ct))!;
            AssertEqual((long)report.Detail.Employees.Count, check.Moves.Single(m => m.Name == "personas to become employees").Count, "the check counted what moved");
            AssertTrue(report.Detail.Findings.Any(f => f.Kind == UpgradeFindingKindEnum.Setting), "settings are in the report too");
            check = await new UpgradeCheckService(settings, _ => null).CheckAsync(driver, ct);
            AssertFalse(check.UpgradePending, "nothing left");
            AssertEqual(0, check.Findings.Count, "and nothing to say");

            await ExecuteAsync(db, "DELETE FROM schema_migrations WHERE version > 153", ct);
            check = await new UpgradeCheckService(settings, _ => null).CheckAsync(driver, ct);
            AssertEqual(UpgradeFindingKindEnum.Schema, check.Blockers().Single().Kind, "too old");
            await ExecuteAsync(db, "INSERT INTO schema_migrations (version, description, applied_utc) VALUES (155, 'test', '2026-01-01T00:00:00Z')", ct);
            await AssertThrowsAsync<MigrationStoppedException>(() => Service(settings).MigrateAsync(driver, ct), "a 1.x database without personas").ConfigureAwait(false);
        }

        private static async Task NewDatabaseAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase db = await IsolatedTestDatabase.CreateAsync("upgradenew", TestTemp.NewDirectory("upgrade_new"), ct);
            using DatabaseDriver driver = Driver(db, _Everything);
            await Service(Settings(db)).MigrateAsync(driver, ct);
            AssertNull(await driver.UpgradeReports.ReadLatestAsync(ct), "no report");
            AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct)).Count, "and nothing left to drop");
        }

        private static Task SettingsAsync(CancellationToken ct)
        {
            AssertEqual("idleCaptainTimeoutSeconds,requireAuthForShutdown", string.Join(",", RetiredSettingsScan.Scan("{\"IdleCaptainTimeoutSeconds\":1, \"requireAuthForShutdown\":true, \"rest\":{\"hostname\":\"*\"},}").Select(e => e.Name).OrderBy(n => n, StringComparer.Ordinal)), "found");
            AssertEqual(0, RetiredSettingsScan.Scan("{\"rest\":{\"idleCaptainTimeoutSeconds\":1}}").Count, "the same word elsewhere is another key");
            AssertEqual("gitHubToken", String.Join(",", RetiredSettingsScan.Scan("{\"gitHubToken\":\"x\",\"remoteControl\":{\"password\":null,\"enrollmentToken\":\"\"}}").Select(e => e.Name)), "a key without a value has nothing to move");
            AssertEqual(0, RetiredSettingsScan.Scan("not json").Count, "broken text");
            AssertEqual(0, RetiredSettingsScan.Scan("{\"idleCaptainTimeoutSeconds\":0,\"requireAuthForShutdown\":false,\"gitHubToken\":null,\"escalationRules\":[]}").Count, "1.x wrote every key; one that holds nothing is not worth reading about");

            string directory = TestTemp.NewDirectory("upgrade_copies");
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = directory, SettingsFilePath = Path.Combine(directory, "settings.json") };
            Directory.CreateDirectory(Path.Combine(directory, "backups", "upgrade-2.0-20260101T000000000Z-v155-to-v163"));
            Directory.CreateDirectory(Path.Combine(directory, "backups", "pre-migration-20250101T000000000Z-v154-to-v155"));
            Directory.CreateDirectory(Path.Combine(directory, "backups", "pre-migration-20270101T000000000Z-v163-to-v170"));
            File.WriteAllText(settings.SettingsFilePath + ClearTextCopies.SettingsCopyMarker + "x", "{}");
            AssertEqual(3, ClearTextCopies.Find(settings).Count, "the copies of 1.x and no later one");
            return Task.CompletedTask;
        }

        /// <summary>
        /// A database with personas and everything that names one, its ledger back at 155.
        /// </summary>
        private static async Task<IsolatedTestDatabase> SeededAsync(string label, CancellationToken ct, Func<IsolatedTestDatabase, DatabaseDriver, Task>? more = null)
        {
            IsolatedTestDatabase db = await IsolatedTestDatabase.CreateAsync("upgrademove" + label, TestTemp.NewDirectory("upgrade_move_" + label), ct);
            using (DatabaseDriver driver = Driver(db, new SchemaPlan(Array.Empty<SchemaRemoval>())))
            {
                await driver.InitializeAsync(ct);
                foreach (string tenant in new[] { _Tenant, "ten_other" }) await driver.Tenants.CreateAsync(new TenantMetadata { Id = tenant, Name = tenant }, ct);
                await PersonaAsync(db, "prs_reviewer", _Tenant, "Reviewer", "persona.reviewer", false, true, 45, ct);
                await ExecuteAsync(db, "UPDATE personas SET description = 'Reads \"everything\"', overrun_action = 'RerouteThenEscalate' WHERE id = 'prs_reviewer'", ct);
                await ExecuteAsync(db, "INSERT INTO persona_captain_priorities (persona_id, priority_order, captain_id) VALUES ('prs_reviewer', 0, 'cpt_first')", ct);
                await ExecuteAsync(db, "INSERT INTO persona_captain_priorities (persona_id, priority_order, runtime, minimum_tier) VALUES ('prs_reviewer', 1, 'Codex', 'Premium')", ct);
                await ExecuteAsync(db, "INSERT INTO persona_escalation_rungs (persona_id, rung_order, model) VALUES ('prs_reviewer', 0, 'm-large')", ct);
                await PersonaAsync(db, "prs_judge", _Tenant, "Judge", "persona.judge", true, true, null, ct);
                await PersonaAsync(db, "prs_old", _Tenant, "Old Hand", "persona.old", false, false, null, ct);
                await PersonaAsync(db, "prs_elsewhere", "ten_other", "Reviewer", "persona.reviewer", false, true, null, ct);
                await PersonaAsync(db, "prs_twin_a", "ten_other", "Twin A", "persona.twin", false, true, null, ct);
                await PersonaAsync(db, "prs_twin_b", null, "Twin", "persona.twin", true, true, 30, ct);

                await CaptainAsync(db, driver, "first", "[\"reviewer\"]", null, ct);
                await CaptainAsync(db, driver, "judge", "[\"Judge\"]", "Judge", ct);
                await CaptainAsync(db, driver, "empty", "[]", null, ct);
                await CaptainAsync(db, driver, "broken", "[\"Judge\"", null, ct);
                await CaptainAsync(db, driver, "free", null, null, ct);

                await driver.Missions.CreateAsync(new Mission("one", "d") { Id = "msn_1", TenantId = _Tenant, EmployeeName = "Reviewer" }, ct);
                await driver.Missions.CreateAsync(new Mission("two", "d") { Id = "msn_2", TenantId = _Tenant, EmployeeName = "nobody" }, ct);
                await driver.Missions.CreateAsync(new Mission("three", "d") { Id = "msn_3", TenantId = _Tenant, EmployeeName = "reviewer" }, ct);
                Pipeline pipeline = new Pipeline("Upgrade") { Id = "ppl_upgrade", TenantId = _Tenant };
                pipeline.Stages.Add(new PipelineStage(1, "Reviewer"));
                pipeline.Stages.Add(new PipelineStage(2, "Judge"));
                await driver.Pipelines.CreateAsync(pipeline, ct);
                Voyage voyage = new Voyage("Upgrade") { Id = "vyg_upgrade", TenantId = _Tenant };
                voyage.CaptainAssignments = new List<CaptainAssignmentOverride> { new CaptainAssignmentOverride { EmployeeName = "*", FallbackTier = CaptainTierEnum.Standard }, new CaptainAssignmentOverride { EmployeeName = "Reviewer", CaptainId = "cpt_first" } };
                await driver.Voyages.CreateAsync(voyage, ct);
                ProjectProfile profile = new ProjectProfile { Id = "ppf_upgrade", TenantId = _Tenant, Name = "Upgrade" };
                await driver.ProjectProfiles.CreateAsync(profile, ct);
                await ExecuteAsync(db, "UPDATE project_profiles SET employee_overrides_json = '[{\"PersonaName\":\"Reviewer\",\"AdditionalInstructions\":\"Be strict\",\"Enabled\":true}]' WHERE id = 'ppf_upgrade'", ct);
                await driver.Vessels.CreateAsync(new Vessel("upgrade-vessel", "https://example.com/upgrade.git") { Id = "vsl_upgrade", TenantId = _Tenant }, ct);
                await ExecuteAsync(db, "UPDATE vessels SET auto_approve = " + (db.Type == DatabaseTypeEnum.Postgresql ? "TRUE" : "1") + " WHERE id = 'vsl_upgrade'", ct);

                // The sign-in every 1.x installation started with.
                UserMaster admin = (await driver.Users.ReadByIdAsync(Constants.DefaultUserId, ct))!;
                admin.PasswordSha256 = UserMaster.ComputePasswordHash(Constants.DefaultUserPassword);
                await driver.Users.UpdateAsync(admin, ct);
                await ExecuteAsync(db, "INSERT INTO credentials (id, tenant_id, user_id, name, bearer_token, active, created_utc, last_update_utc) VALUES ('crd_default', '" + Constants.DefaultTenantId + "', '" + Constants.DefaultUserId
                    + "', 'Default', '" + Constants.DefaultBearerToken + "', " + (db.Type == DatabaseTypeEnum.Postgresql ? "TRUE" : "1") + ", '2026-01-01 00:00:00', '2026-01-01 00:00:00')", ct);
                if (more != null) await more(db, driver);
            }

            await RewindAsync(db, ct);
            return db;
        }

        private static async Task PersonaAsync(IsolatedTestDatabase db, string id, string? tenantId, string name, string template, bool builtIn, bool active, int? budget, CancellationToken ct)
        {
            bool postgresql = db.Type == DatabaseTypeEnum.Postgresql;
            string Flag(bool value) => postgresql ? (value ? "TRUE" : "FALSE") : (value ? "1" : "0");
            string now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.ffffff", System.Globalization.CultureInfo.InvariantCulture) + (postgresql ? "+00" : "");
            await ExecuteAsync(db, "INSERT INTO personas (id, tenant_id, scope, name, prompt_template_name, is_built_in, active, priority_availability, priority_exhaustion, stage_budget_minutes, created_utc, last_update_utc) VALUES ('"
                + id + "', " + (tenantId == null ? "NULL" : "'" + tenantId + "'") + ", 'TenantWide', '" + name + "', '" + template + "', " + Flag(builtIn) + ", " + Flag(active) + ", 'FallThrough', 'Wait', "
                + (budget.HasValue ? budget.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "NULL") + ", '" + now + "', '" + now + "')", ct);
        }

        private static async Task CaptainAsync(IsolatedTestDatabase db, DatabaseDriver driver, string name, string? allowed, string? preferred, CancellationToken ct)
        {
            await driver.Captains.CreateAsync(new Captain(name) { Id = "cpt_" + name, TenantId = _Tenant }, ct);
            await ExecuteAsync(db, "UPDATE captains SET allowed_personas = " + (allowed == null ? "NULL" : "'" + allowed + "'") + ", preferred_persona = " + (preferred == null ? "NULL" : "'" + preferred + "'") + " WHERE id = 'cpt_" + name + "'", ct);
        }

        /// <summary>Gives the columns migration 164 renames their 1.x names again and empties what the later migrations fill.</summary>
        private static async Task RewindAsync(IsolatedTestDatabase db, CancellationToken ct)
        {
            // The last thing a migration makes tells whether it ran.
            await ExecuteAsync(db, "DROP INDEX idx_credentials_kind_expires", ct);
            await ExecuteAsync(db, "DROP INDEX idx_missions_employee_name", ct);
            await ExecuteAsync(db, "DROP INDEX idx_pipeline_stages_employee_name", ct);
            foreach (SchemaOperation operation in EmployeeNamesSchema.Definition.Operations.Where(o => o.Kind == SchemaOperationKindEnum.RenameColumn))
                await ExecuteAsync(db, SchemaSqlGenerator.RenameColumn(db.Type, operation.Table, operation.NewName!, operation.Name!), ct);
            foreach (string table in EmployeeNamesSchema.DutyTables.Append("pipeline_stages")) await ExecuteAsync(db, "UPDATE " + table + " SET duty = NULL", ct);
            await ExecuteAsync(db, "DELETE FROM schema_migrations WHERE version > " + MigrationBackupService.LastSchemaVersionBefore20, ct);
        }

        private static async Task MuxCaptainAsync(IsolatedTestDatabase db, string id, string? loginId, string options, CancellationToken ct)
        {
            using DatabaseDriver driver = Driver(db, new SchemaPlan(Array.Empty<SchemaRemoval>()));
            await driver.Captains.CreateAsync(new Captain(id) { Id = id, TenantId = _Tenant, Runtime = AgentRuntimeEnum.Mux, LoginId = loginId, RuntimeOptionsJson = options }, ct);
        }

        /// <summary>Every persona as the employee it should become.</summary>
        private static async Task<List<string>> PersonaRowsAsync(IsolatedTestDatabase db, CancellationToken ct)
        {
            string active = db.Type == DatabaseTypeEnum.Postgresql ? "p.active" : "p.active = 1";
            return await db.QueryStringsAsync("SELECT COALESCE(p.tenant_id, 'default') || '|' || p.name || '|' || p.scope || '|' || COALESCE(p.description, '') || '|' || REPLACE(p.prompt_template_name, 'persona.', 'employee.') || '|' || COALESCE(CAST(p.stage_budget_minutes AS TEXT), '') || '|' || CAST(p.created_utc AS TEXT) || '|' || CASE WHEN " + active
                + " THEN 'Active' ELSE 'Retired' END FROM personas p ORDER BY 1", ct);
        }

        private static async Task<List<string>> EmployeeRowsAsync(IsolatedTestDatabase db, CancellationToken ct)
        {
            // Every built-in employee of these databases that is not the default tenant's or the Judge's own is an added one.
            return await db.QueryStringsAsync("SELECT tenant_id || '|' || name || '|' || scope || '|' || COALESCE(description, '') || '|' || prompt_template_name || '|' || COALESCE(CAST(stage_budget_minutes AS TEXT), '') || '|' || CAST(created_utc AS TEXT) || '|' || status FROM employees "
                + "WHERE is_built_in = 0 OR tenant_id = 'default' OR id = 'emp_judge' ORDER BY 1", ct);
        }

        private static async Task<string> StateAsync(IsolatedTestDatabase db, CancellationToken ct)
        {
            List<string> rows = await EmployeeRowsAsync(db, ct);
            rows.AddRange(await db.QueryStringsAsync("SELECT employee_id || content_hash || id FROM employee_revisions ORDER BY 1", ct));
            rows.AddRange(await db.QueryStringsAsync("SELECT id || COALESCE(employee_id, '') FROM missions ORDER BY 1", ct));
            rows.AddRange(await db.QueryStringsAsync("SELECT captain_id || duty FROM captain_allowed_duties ORDER BY 1", ct));
            rows.AddRange(await db.QueryStringsAsync("SELECT employee_overrides_json FROM project_profiles ORDER BY 1", ct));
            rows.AddRange(await db.QueryStringsAsync("SELECT report_json FROM upgrade_reports ORDER BY id", ct));
            return string.Join("\n", rows);
        }

        private static async Task ExecuteAsync(IsolatedTestDatabase db, string sql, CancellationToken ct)
        {
            await db.QueryStringsAsync(sql, ct);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        }

        private static ArmadaSettings Settings(IsolatedTestDatabase db)
        {
            string directory = db.SqlitePath != null ? Path.GetDirectoryName(db.SqlitePath)! : TestTemp.NewDirectory("upgrade_move_data");
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = directory, Database = db.Settings, SettingsFilePath = Path.Combine(directory, "settings.json") };
            using DatabaseDriver driver = Driver(db, _Everything);
            settings.Database.ConfirmedBackupForSchemaVersion = driver.GetLatestSchemaVersion();
            return settings;
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase db, SchemaPlan plan)
        {
            DatabaseDriver driver = DatabaseDriverFactory.Create(db.Settings, QuietLogging());
            driver.SchemaPlan = plan;
            return driver;
        }

        private static MigrationBackupService Service(ArmadaSettings settings)
        {
            return new MigrationBackupService(settings, QuietLogging(), null, _ => null) { DatabaseInUseWaitSeconds = 2 };
        }

        private static LoggingModule QuietLogging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
