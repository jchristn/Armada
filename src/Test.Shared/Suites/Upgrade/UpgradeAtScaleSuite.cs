namespace Test.Shared.Suites.Upgrade
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Microsoft.Data.Sqlite;
    using Npgsql;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The upgrade to 2.0 on a database large enough to time (AG-11.8), made by a real 1.7.0 or 1.8.0 Admiral and filled by
    /// <see cref="UpgradeScaleSeed"/>: what moved against the old tables, what the check said beforehand against what the
    /// upgrade did, an interruption at every migration and every drop, an Admiral killed on the way, the migrations taken one
    /// phase at a time, the backup after restarts, the stored shapes, and a backup of the old release restored into 2.0.
    /// Needs the baseline host of scripts/common/run-upgrade-test.sh. ARMADA_UPGRADE_SCALE sets the missions of the large
    /// database in thousands (default 20). Cases share state and run in order.
    /// </summary>
    public sealed class UpgradeAtScaleSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Upgrade.AtScale";
        private const string _Stop = "upgrade_stop";
        private const string _Hold = "upgrade_hold";

        // What the check calls a count, and what the upgrade calls it.
        private static readonly Dictionary<string, string> _SameCount = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "built-in employees to add to other tenants", "built-in employees added to other tenants" },
            { "captain priorities to move", "captain priorities moved" },
            { "ladder rungs to move", "ladder rungs moved" },
            { "pipeline stages to get a duty", "pipeline stages given a duty" },
            { "captain duties to write", "captain duties written" },
            { "project profile overrides to key by employee", "project profile overrides keyed by employee" },
            { "Mux captains to bind to a login", "Mux captains bound to a login" },
            { "captains to free of the configDirectory option", "captains freed of the configDirectory option" },
            { "planning_sessions to carry over as conversations", "planning_sessions carried over as conversations" },
            { "planning_session_messages to carry over as conversation messages", "planning_session_messages carried over as conversation messages" },
            { "objective_refinement_sessions to carry over as conversations", "objective_refinement_sessions carried over as conversations" },
            { "objective_refinement_messages to carry over as conversation messages", "objective_refinement_messages carried over as conversation messages" },
            { "voyages to link to the conversation they came from", "voyages linked to the conversation they came from" },
            { "objectives whose sessions become conversations", "objectives whose sessions became conversations" },
            { "captains to free from a session", "captains freed from a session" },
            { "signals to carry over as events", "signals carried over as events" },
            { "open proposals to close because their tool is gone", "open proposals closed because their tool is gone" },
            { "captains to give a command policy", "captains given a command policy" },
            { "vessels to give a command rule", "vessels given a command rule" },
            { "deny rules to carry to a renamed tool", "deny rules carried to a renamed tool" },
            { "tokens to hash", "tokens hashed" },
            { "default tokens to retire", "default tokens retired" },
            { "default passwords to disable", "default passwords disabled" },
            { "keys to move into the vault", "keys moved into the vault" },
            { "records of ten_system to rename in default", "records of ten_system renamed in default" },
            { "unused copies of built-in employees to remove", "unused copies of built-in employees removed" },
            { "identical captain selection policies to join", "identical captain selection policies joined" }
        };

        // Where one phase of the 2.0 branch ended, and the items whose removals it made.
        private static readonly int[] _PhaseEnds = new[] { 169, 214, 224, 239, 254, 264, 269, 289, Int32.MaxValue };
        private static readonly string[] _Phases = new[] { "AG-1.", "AG-2.", "AG-3.", "AG-4.", "AG-5.", "AG-6.", "AG-7.", "AG-8.", "AG-9." };

        private string _WorkDir = "";
        private IsolatedTestDatabase? _Large;
        private IsolatedTestDatabase? _Small;
        private IsolatedTestDatabase? _Upgraded;
        private string _UpgradedDir = "";
        private IsolatedTestDatabase? _Straight;
        private byte[]? _BackupZip;
        private Dictionary<string, long> _Before = new Dictionary<string, long>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Upgrade at scale, interrupted, in steps and from a backup (" + (Environment.GetEnvironmentVariable(BaselineArmadaProcess.BaselineRefEnvVar) ?? "baseline") + ")", new List<TestCaseDescriptor>
            {
                Case("baseline_seeded", "The old Admiral makes the database, and it is filled on the old schema", SeedAsync),
                Case("check_and_upgrade_agree", "The large database upgrades in one run: every row is there, nothing old is left, and the check had said all of it beforehand", UpgradeLargeAsync),
                Case("stored_shapes_read", "Every stored shape of the old release that carries a renamed word reads under the new one", ShapesAsync),
                Case("deny_rules_still_refuse", "A Deny rule on a renamed tool refuses the new one, for the same scope and creator; an Allow rule is not rewritten", RulesAsync),
                Case("pipelines_dispatch", "A pipeline of the old release dispatches without an edit, each stage to the employee its persona became", DispatchAsync),
                Case("stopped_at_every_migration", "Stopped at each migration in turn, the next start goes on from there, and the end is the same as in one run", StopAtEachMigrationAsync),
                Case("stopped_at_every_drop", "Stopped at each drop in turn, none is made; the next start makes all of them", StopAtEachDropAsync),
                Case("killed_process_resumes", "An Admiral killed three times during the upgrade finishes it at the next start", KillAsync),
                Case("one_phase_at_a_time", "The migrations and drops of one phase after another end with the schema and the rows of one run", PhasesAsync),
                Case("backup_survives_restarts", "The backup opens, passes the check, holds the old rows, and is still there after three restarts", BackupAsync),
                Case("old_backup_restored", "A backup ZIP of the old release, restored into 2.0 with its settings file, upgrades at the next start", RestoreAsync),
                Case("cleanup", "Drop the databases", CleanupAsync)
            });
        }

        #endregion

        #region Private-Methods

        private async Task SeedAsync(CancellationToken ct)
        {
            _WorkDir = TestTemp.NewDirectory("upgradescale");
            IsolatedTestDatabase made = await IsolatedTestDatabase.CreateAsync("scale", Path.Combine(_WorkDir, "data"), ct).ConfigureAwait(false);
            _Small = made;
            await RunBaselineAsync(_ => Task.CompletedTask).ConfigureAwait(false);
            _Large = await made.CopyAsync("large", Path.Combine(_WorkDir, "large-source"), ct).ConfigureAwait(false);
            await UpgradeScaleSeed.RunAsync(made, 1, ct).ConfigureAwait(false);
            int thousands = Int32.TryParse(Environment.GetEnvironmentVariable("ARMADA_UPGRADE_SCALE"), out int wanted) ? Math.Clamp(wanted, 1, 500) : 20;
            await UpgradeScaleSeed.RunAsync(_Large, thousands, ct).ConfigureAwait(false);
            if (made.Type != DatabaseTypeEnum.Sqlite) return;

            // The old release makes its own backup of a filled database, with the settings file it runs on.
            using IsolatedTestDatabase kept = await made.CopyAsync("kept", Path.Combine(_WorkDir, "kept"), ct).ConfigureAwait(false);
            await RunBaselineAsync(async old => _BackupZip = await old.Client.GetByteArrayAsync("/api/v1/backup", ct).ConfigureAwait(false)).ConfigureAwait(false);
            SqliteConnection.ClearAllPools();
            foreach (string end in new[] { "-wal", "-shm" }) File.Delete(made.SqlitePath + end);
            File.Copy(kept.SqlitePath!, made.SqlitePath!, true);
            AssertTrue(_BackupZip!.Length > 1000, "the old release made a backup");
        }

        private async Task RunBaselineAsync(Func<BaselineArmadaProcess, Task> body)
        {
            using BaselineArmadaProcess baseline = await BaselineArmadaProcess.StartAsync(Environment.GetEnvironmentVariable(BaselineArmadaProcess.HostPathEnvVar)!, _WorkDir, _Small!.Settings).ConfigureAwait(false);
            await body(baseline).ConfigureAwait(false);
            AssertTrue(await baseline.StopAsync(TimeSpan.FromSeconds(60)).ConfigureAwait(false), "the old Admiral stopped: " + baseline.Output);
            SqliteConnection.ClearAllPools();
        }

        private async Task UpgradeLargeAsync(CancellationToken ct)
        {
            _UpgradedDir = Path.Combine(_WorkDir, "large");
            _Upgraded = await _Large!.CopyAsync("upgraded", _UpgradedDir, ct).ConfigureAwait(false);
            ArmadaSettings settings = SettingsFor(_Upgraded, _UpgradedDir);
            settings.Database.ConfirmedBackupForSchemaVersion = 0;
            _Before = await CountsAsync(_Upgraded, ct).ConfigureAwait(false);
            List<string> schema = await _Upgraded.SnapshotSchemaAsync(ct).ConfigureAwait(false);

            UpgradeCheckReport check;
            UpgradeReport report;
            Stopwatch clock = Stopwatch.StartNew();
            using (DatabaseDriver driver = Driver(_Upgraded))
            {
                check = await new UpgradeCheckService(settings, _ => null).CheckAsync(driver, ct).ConfigureAwait(false);
                long checking = clock.ElapsedMilliseconds;
                AssertEqual(String.Join("\n", schema), String.Join("\n", await _Upgraded.SnapshotSchemaAsync(ct).ConfigureAwait(false)), "the check changes nothing");
                MigrationBackupService service = new MigrationBackupService(settings, Quiet(), null, _ => null);
                if (_Upgraded.Type == DatabaseTypeEnum.Postgresql)
                {
                    await AssertThrowsAsync<MigrationBackupRequiredException>(() => service.MigrateAsync(driver, ct), "no confirmed backup").ConfigureAwait(false);
                    AssertEqual(String.Join("\n", schema), String.Join("\n", await _Upgraded.SnapshotSchemaAsync(ct).ConfigureAwait(false)), "a refused upgrade changes nothing");
                    settings.Database.ConfirmedBackupForSchemaVersion = driver.GetLatestSchemaVersion();
                }

                clock.Restart();
                await service.MigrateAsync(driver, ct).ConfigureAwait(false);
                Console.WriteLine("    " + _Before.Values.Sum() + " rows: check " + checking + " ms, backup and upgrade " + clock.ElapsedMilliseconds + " ms, " + _Upgraded.Type + " from schema " + check.CurrentSchemaVersion);
                report = (await driver.UpgradeReports.ReadLatestAsync(ct).ConfigureAwait(false))!;
                AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct).ConfigureAwait(false)).Count, "no old table or column is left");
            }

            AssertEqual(UpgradeReportStatusEnum.Completed, report.Status);
            await AssertCarriedAsync(_Upgraded, _Before, ct).ConfigureAwait(false);
            AssertSaidBefore(check, report, _Upgraded.Type);
        }

        // Every count, drop and change of name that the report has was in the check.
        private static void AssertSaidBefore(UpgradeCheckReport check, UpgradeReport report, DatabaseTypeEnum provider)
        {
            AssertEqual(String.Join("\n", report.Detail.Dropped.OrderBy(d => d, StringComparer.Ordinal)), String.Join("\n", check.Drops.OrderBy(d => d, StringComparer.Ordinal)), "the drops the check listed");
            Dictionary<string, long> said = check.Moves.ToDictionary(m => m.Name, m => m.Count, StringComparer.Ordinal);
            Dictionary<string, long> done = report.Detail.Counts.Where(c => c.Count > 0).ToDictionary(c => c.Name, c => c.Count, StringComparer.Ordinal);
            List<string> wrong = new List<string>();
            foreach (KeyValuePair<string, string> pair in _SameCount)
            {
                long before = said.TryGetValue(pair.Key, out long expected) ? expected : 0;
                long after = done.TryGetValue(pair.Value, out long actual) ? actual : 0;
                if (before != after) wrong.Add(pair.Key + ": " + before + ", then " + after);
                bool absent = pair.Key.StartsWith("identical", StringComparison.Ordinal) || (provider == DatabaseTypeEnum.Postgresql && (pair.Key.StartsWith("planning_", StringComparison.Ordinal) || pair.Key.StartsWith("voyages to link", StringComparison.Ordinal)));
                if (before == 0 && !absent) wrong.Add("the seed has nothing for: " + pair.Key);
                done.Remove(pair.Value);
            }

            foreach (string table in done.Keys.Where(k => k.EndsWith(" given an employee", StringComparison.Ordinal)).ToList())
            {
                string name = "rows of " + table.Replace(" given an employee", "", StringComparison.Ordinal) + " to get an employee";
                if (!said.TryGetValue(name, out long expected) || expected != done[table]) wrong.Add(name + ": " + expected + ", then " + done[table]);
                done.Remove(table);
            }

            // The upgrade moves its own new rows too, so the check gives a lower bound here; a login is made for a directory the check names.
            done.Remove("Mux logins created");
            long moving = said.TryGetValue("records to move from ten_system to default", out long records) ? records : 0;
            long moved = done.TryGetValue("records moved from ten_system to default", out long total) ? total : 0;
            if (moving == 0 || moving > moved) wrong.Add("records of ten_system: " + moving + ", then " + moved);
            done.Remove("records moved from ten_system to default");
            wrong.AddRange(done.Select(d => "the check said nothing of: " + d.Key + " " + d.Value));

            string[] after2 = report.Detail.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.SystemTenantMoved).Select(f => f.Subject + " | " + f.Message).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            string[] before2 = check.Findings.Where(f => f.Kind == UpgradeFindingKindEnum.SystemTenantMoved).Select(f => f.Subject + " | " + f.Message).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            wrong.AddRange(after2.Except(before2, StringComparer.Ordinal).Select(f => "not said before: " + f));
            wrong.AddRange(before2.Except(after2, StringComparer.Ordinal).Select(f => "said, but not done: " + f));
            string[] rulesBefore = check.Findings.Where(f => f.Subject.StartsWith("command rule ", StringComparison.Ordinal)).Select(f => f.Severity + " " + f.Subject + " | " + f.Message).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            string[] rulesAfter = report.Detail.Findings.Where(f => f.Subject.StartsWith("command rule ", StringComparison.Ordinal)).Select(f => f.Severity + " " + f.Subject + " | " + f.Message).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            AssertEqual(String.Join("\n", rulesBefore), String.Join("\n", rulesAfter), "the same lines on command rules");
            AssertEqual("5 carried, 2 for a person", rulesAfter.Count(r => r.StartsWith("Info", StringComparison.Ordinal)) + " carried, " + rulesAfter.Count(r => r.StartsWith("Warning", StringComparison.Ordinal)) + " for a person");
            AssertFalse(check.Findings.Any(f => f.Subject.Contains("get_mission_log", StringComparison.Ordinal)), "a rule on a tool that stays is not");
            AssertEqual("", String.Join("\n", wrong.Take(40)), "the check and the upgrade agree");
        }

        // The rows of the old tables, counted on the old schema.
        private static async Task<Dictionary<string, long>> CountsAsync(IsolatedTestDatabase database, CancellationToken ct)
        {
            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (string table in new[] { "missions", "voyages", "stage_outcomes", "token_usage", "events", "signals", "users", "fleets", "vessels", "captains", "personas", "persona_captain_priorities", "persona_escalation_rungs", "pipelines", "pipeline_stages",
                "prompt_templates", "objectives", "ask_threads", "ask_messages", "ask_action_proposals", "ask_tracked_work", "planning_sessions", "planning_session_messages", "objective_refinement_sessions", "objective_refinement_messages", "workflow_profiles", "project_profiles", "model_endpoints", "credentials" })
            {
                // 1.x never created the planning tables on PostgreSQL.
                bool missing = database.Type == DatabaseTypeEnum.Postgresql && table.StartsWith("planning_", StringComparison.Ordinal);
                counts[table] = missing ? 0 : await database.CountAsync(table, ct).ConfigureAwait(false);
            }

            return counts;
        }

        private static async Task AssertCarriedAsync(IsolatedTestDatabase database, Dictionary<string, long> before, CancellationToken ct)
        {
            List<string> wrong = new List<string>();
            foreach (string table in new[] { "missions", "voyages", "stage_outcomes", "token_usage", "users", "fleets", "vessels", "captains", "objectives", "workflow_profiles", "project_profiles", "model_endpoints", "credentials" })
                await ExpectAsync(database, wrong, table, before[table], "SELECT COUNT(*) FROM " + table, ct).ConfigureAwait(false);

            // An Admiral that started adds its own pipelines and templates.
            await ExpectAsync(database, wrong, "seeded pipelines", 30, "SELECT COUNT(*) FROM pipelines WHERE id LIKE 'ppl_scale_%'", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "seeded pipeline stages", 90, "SELECT COUNT(*) FROM pipeline_stages WHERE id LIKE 'pps_scale_%'", ct).ConfigureAwait(false);
            long orphans = before["planning_sessions"] > 0 ? 1 : 0;
            long perSession = before["planning_session_messages"] / Math.Max(1, before["planning_sessions"]);
            await ExpectAsync(database, wrong, "threads and sessions", before["ask_threads"] + before["planning_sessions"] + before["objective_refinement_sessions"] - orphans, "SELECT COUNT(*) FROM conversations", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "messages", before["ask_messages"] + before["planning_session_messages"] + before["objective_refinement_messages"] - perSession, "SELECT COUNT(*) FROM conversation_messages", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "proposals", before["ask_action_proposals"], "SELECT COUNT(*) FROM proposals", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "tracked work", before["ask_tracked_work"], "SELECT COUNT(*) FROM tracked_work", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "seeded events", before["missions"] / 1000 * 6000, "SELECT COUNT(*) FROM events WHERE id LIKE 'evt_scale_%'", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "signals that were not events already", before["signals"] - before["missions"] / 1000 * 500 / 6 * 2, "SELECT COUNT(*) FROM events WHERE id LIKE 'evt_sig_%'", ct, 2).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "seeded personas", 90, "SELECT COUNT(*) FROM employees WHERE id LIKE 'emp_scale_%'", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "priorities", before["persona_captain_priorities"], "SELECT COUNT(*) FROM employee_captain_priorities p WHERE p.employee_id LIKE 'emp_scale_%'", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "rungs", before["persona_escalation_rungs"], "SELECT COUNT(*) FROM employee_ladder_rungs p WHERE p.employee_id LIKE 'emp_scale_%'", ct).ConfigureAwait(false);
            foreach (string table in new[] { "missions", "stage_outcomes", "pipeline_stages" })
            {
                string tenant = table == "pipeline_stages" ? "(SELECT p.tenant_id FROM pipelines p WHERE p.id = m.pipeline_id)" : "m.tenant_id";
                string seeded = table == "missions" ? "msn_scale_%" : table == "stage_outcomes" ? "sto_scale_%" : "pps_scale_%";
                await ExpectAsync(database, wrong, table + " without the employee of its name and tenant", 0, "SELECT COUNT(*) FROM " + table + " m WHERE m.id LIKE '" + seeded + "' AND NOT EXISTS (SELECT 1 FROM employees e WHERE e.id = m.employee_id AND (e.name = m.employee_name OR (e.is_built_in = 1 AND m.employee_name IN ('Worker', 'Judge', 'Architect'))) AND e.tenant_id = " + tenant + ")", ct).ConfigureAwait(false);
                await ExpectAsync(database, wrong, table + " without a duty", 0, "SELECT COUNT(*) FROM " + table + " WHERE id LIKE '" + seeded + "' AND duty IS NULL", ct).ConfigureAwait(false);
            }

            foreach (string table in new[] { "missions", "events", "conversations", "fleets", "vessels", "captains", "employees", "pipelines" })
                await ExpectAsync(database, wrong, table + " left in ten_system", 0, "SELECT COUNT(*) FROM " + table + " WHERE tenant_id = 'ten_system'", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "seeded tokens found by their hash", 1, "SELECT COUNT(*) FROM credentials WHERE id = 'crd_scale_7' AND token_hash = '" + CredentialTokens.Hash("token-of-scale-7") + "'", ct).ConfigureAwait(false);
            await ExpectAsync(database, wrong, "vessels whose token is in the vault", 22, "SELECT COUNT(*) FROM vessels v JOIN secrets s ON s.id = v.github_token_secret_id WHERE v.id LIKE 'vsl_scale_%'", ct).ConfigureAwait(false);
            string old = String.Join("\n", (await database.SnapshotSchemaAsync(ct).ConfigureAwait(false)).Where(c => new[] { "credentials.bearer_token:", "personas.", "signals.", "planning_sessions.", "ask_threads.", "vessels.auto_approve:", "voyages.captain_overrides_json:", "model_endpoints.api_key:" }.Any(p => c.StartsWith(p, StringComparison.Ordinal))));
            if (old.Length > 0) wrong.Add("still there: " + old);
            AssertEqual("", String.Join("\n", wrong), "every row was carried over");
        }

        private static async Task ExpectAsync(IsolatedTestDatabase database, List<string> wrong, string what, long expected, string sql, CancellationToken ct, long within = 0)
        {
            long actual = Int64.Parse((await database.QueryStringsAsync(sql, ct).ConfigureAwait(false)).Single(), CultureInfo.InvariantCulture);
            if (Math.Abs(actual - expected) > within) wrong.Add(what + ": " + actual + ", expected " + expected);
        }

        private async Task ShapesAsync(CancellationToken ct)
        {
            using DatabaseDriver db = Driver(_Upgraded!);
            AssertEqual(CaptainTargetSourceEnum.Employee, (await db.Missions.ReadAsync("msn_scale_9", ct).ConfigureAwait(false))!.CaptainTargetSource);
            AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, (await db.Missions.ReadAsync("msn_scale_1", ct).ConfigureAwait(false))!.StageOverrunAction);
            AssertEqual(MissionNoteKindEnum.TierUp, (await db.Missions.ReadAsync("msn_scale_50", ct).ConfigureAwait(false))!.Notes.Single().Kind);
            AssertEqual(StageDispositionEnum.TieredUp, (await db.StageOutcomes.ReadAsync("sto_scale_20", ct).ConfigureAwait(false))!.Disposition);
            AssertEqual(StageCheckReasonEnum.ReviewEmployee, (await db.StageOutcomes.ReadAsync("sto_scale_1", ct).ConfigureAwait(false))!.StageCheckReason);
            AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, (await db.Captains.ReadAsync("cpt_scale_6", ct).ConfigureAwait(false))!.OverrunAction);
            AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, (await db.Employees.ReadAsync("emp_scale_6", ct).ConfigureAwait(false))!.OverrunAction);
            AssertEqual(0L, Int64.Parse((await _Upgraded!.QueryStringsAsync("SELECT COUNT(*) FROM pipeline_stages WHERE overrun_action = 'RerouteThenEscalate'", ct).ConfigureAwait(false)).Single(), CultureInfo.InvariantCulture), "stages");
            PushDevice device = (await db.PushDevices.ReadAsync("psd_shape", ct).ConfigureAwait(false))!;
            AssertTrue(device.Categories.Contains(PushCategoryEnum.Proposal) && device.Categories.Contains(PushCategoryEnum.MissionTieredUp), "push categories");
            ModelAlert alert = (await db.ModelAlerts.ReadAsync("mal_shape", ct).ConfigureAwait(false))!;
            AssertEqual(ModelAlertRuleEnum.TierUpsInARow, alert.Rule);
            AssertEqual(ModelAlertActionEnum.RemoveFromEmployee, alert.Actions.Single().Action);
            AssertEqual("Judge", alert.EmployeeName);
            ModelProfileRevision revision = (await db.ModelProfiles.ReadRevisionAsync("mpr_shape", ct).ConfigureAwait(false))!;
            AssertEqual("Judge", revision.EvaluationReport!.EmployeeOutcomes.Single().EmployeeName, "evaluation report");
            AssertContains("\"persona\":\"Judge\"", (await db.BatteryRuns.ReadAsync("btr_shape", ct).ConfigureAwait(false))!.ConfigurationJson!, "the configuration of a battery run is shown as it was recorded");
            RecoveryStateEntry state = (await db.RecoveryState.ReadAsync("ShapeKind", "msn_scale_1", ct).ConfigureAwait(false))!;
            StageTimeEventPayload payload = JsonSerializer.Deserialize<StageTimeEventPayload>(state.PayloadJson, StoredNames.Accept(new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter() } }))!;
            AssertEqual(WorkRecoveryActionEnum.TierUp, payload.Action);
            AssertEqual("Worker", PapercutService.TryFromEvent((await db.Events.ReadAsync("evt_scale_1", ct).ConfigureAwait(false))!)!.EmployeeName, "papercut");
            EnumerationResult<ArmadaEvent> tierUps = await db.Events.EnumerateAsync(new EnumerationQuery { EventType = "mission.tiered_up", MaxResults = 1 }, ct).ConfigureAwait(false);
            AssertEqual(_Before["missions"] / 1000 * 1200, tierUps.TotalRecords, "a filter on the new event type finds the old rows");
            PromptTemplate template = (await db.PromptTemplates.ReadByNameAsync("employee.shape", ct).ConfigureAwait(false))!;
            AssertEqual("You are {MissionEmployee}. {EmployeePrompt}", template.Content);
            AssertEqual(ProposalStatusEnum.Stale, (await db.Proposals.ReadAsync(Constants.DefaultTenantId, "apr_scale_2", ct).ConfigureAwait(false))!.Status, "a proposal for a removed tool");
            AssertEqual(ProposalStatusEnum.Pending, (await db.Proposals.ReadAsync(Constants.DefaultTenantId, "apr_scale_5", ct).ConfigureAwait(false))!.Status, "a proposal for a tool that stays");
            Captain allowed = (await db.Captains.ReadAsync("cpt_scale_5", ct).ConfigureAwait(false))!;
            AssertEqual(CliPermissionPolicyEnum.Bypass, allowed.CliPermissionPolicy, "autoApprove became a policy");
            AssertFalse((allowed.RuntimeOptionsJson ?? "").Contains("autoApprove", StringComparison.Ordinal), "and left the options");
            WorkflowProfile profile = (await db.WorkflowProfiles.ReadAsync("wfp_scale_2", null, ct).ConfigureAwait(false))!;
            AssertEqual("SCALE_2", profile.RequiredInputs.First().Key, "the inputs of a workflow profile");
        }

        private async Task RulesAsync(CancellationToken ct)
        {
            List<string> rows = await _Upgraded!.QueryStringsAsync("SELECT COALESCE(tenant_id, '-') || ' ' || scope || ' ' || COALESCE(vessel_id, '-') || ' ' || COALESCE(created_by_user_id, '-') || ' ' || action || ' ' || pattern "
                + "FROM cli_permission_rules WHERE pattern LIKE 'mcp__armada__%'", ct).ConfigureAwait(false);
            string[] expected = new[]
            {
                "default Global - - Deny mcp__armada__retire_employee",
                "default Global - - Allow mcp__armada__get_mission_log",
                "default Vessel vsl_scale_2 usr_scale_2 Deny mcp__armada__create_employee",
                "default Vessel vsl_scale_2 usr_scale_2 Deny mcp__armada__hire_employee",
                "default Global - - Deny mcp__armada__delete_objective(objectiveId:obj_1)",
                "default Global - - Deny mcp__armada__delete_conversation",
                "default Global - - Deny mcp__armada__enumerate",
                "default Global - - Allow mcp__armada__update_persona",
                "default Global - - Deny mcp__armada__restore"
            };
            AssertEqual(String.Join("\n", expected.OrderBy(r => r, StringComparer.Ordinal)), String.Join("\n", rows.OrderBy(r => r, StringComparer.Ordinal)), "the rules after the upgrade");

            using DatabaseDriver driver = Driver(_Upgraded);
            string[] calls = new[] { "retire_employee", "delete_conversation", "enumerate", "create_employee", "hire_employee" };
            List<CliPermissionRule> onVessel = await driver.CliPermissionRules.EnumerateApplicableAsync("default", null, "vsl_scale_2", null, ct).ConfigureAwait(false);
            foreach (string tool in calls)
                AssertEqual(CliPermissionRuleActionEnum.Deny, CliPermissionRuleMatcher.Evaluate(onVessel.Where(r => r.Pattern != "*"), "mcp__armada__" + tool, "{}", null).Action, tool + " is refused");
            List<CliPermissionRule> elsewhere = await driver.CliPermissionRules.EnumerateApplicableAsync("default", null, "vsl_scale_4", null, ct).ConfigureAwait(false);
            AssertNull(CliPermissionRuleMatcher.Evaluate(elsewhere, "mcp__armada__hire_employee", "{}", null).Action, "the rule of one vessel stays with it");
            AssertNull(CliPermissionRuleMatcher.Evaluate(elsewhere, "mcp__armada__update_employee", "{}", null).Action, "an Allow rule opens nothing new");
        }

        private Task<InProcessArmadaServer> ServeAsync()
        {
            return InProcessArmadaServer.StartAsync(_UpgradedDir, _Upgraded!.Settings, settings =>
            {
                foreach (AgentSettings agent in settings.Agents) agent.Command = "armada-upgrade-test-no-such-agent";
            });
        }

        private async Task DispatchAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await ServeAsync().ConfigureAwait(false);
            string request = JsonSerializer.Serialize(new { Title = "After the upgrade", VesselId = "vsl_scale_2", PipelineId = "ppl_scale_2", Missions = new[] { new { Title = "First", Description = "First." } } });
            using StringContent body = new StringContent(request, System.Text.Encoding.UTF8, "application/json");
            using HttpResponseMessage answer = await server.Client.PostAsync("/api/v1/voyages", body, ct).ConfigureAwait(false);
            string text = await answer.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            AssertTrue(answer.IsSuccessStatusCode, "dispatched: " + text);
            List<string> stages = await _Upgraded!.QueryStringsAsync("SELECT m.employee_name || ' ' || m.duty || ' ' || e.tenant_id FROM missions m JOIN voyages v ON v.id = m.voyage_id JOIN employees e ON e.id = m.employee_id WHERE v.title = 'After the upgrade'", ct).ConfigureAwait(false);
            AssertEqual("Code Reviewer Judge default|Software Engineer Build default|scale-persona-0 Build default", String.Join("|", stages.OrderBy(s => s, StringComparer.Ordinal)), "one mission for each stage");
        }

        private async Task StopAtEachMigrationAsync(CancellationToken ct)
        {
            _Straight = await _Small!.CopyAsync("straight", Path.Combine(_WorkDir, "straight"), ct).ConfigureAwait(false);
            await MigrateAsync(_Straight, Path.Combine(_WorkDir, "straight"), ct).ConfigureAwait(false);

            string directory = Path.Combine(_WorkDir, "stopped");
            using IsolatedTestDatabase stopped = await _Small!.CopyAsync("stopped", directory, ct).ConfigureAwait(false);
            int start = Version(await stopped.QueryStringsAsync("SELECT MAX(version) FROM schema_migrations", ct).ConfigureAwait(false));
            List<int> versions = Versions(stopped).Where(v => v > start).ToList();
            AssertTrue(versions.Count > 100, "a migration for every step of 2.0");
            int reached = start;
            int backups = 0;
            foreach (int version in versions)
            {
                await SetStopAsync(stopped, version, ct).ConfigureAwait(false);
                bool failed = false;
                try { await MigrateAsync(stopped, directory, ct).ConfigureAwait(false); }
                catch (DbException) { failed = true; }
                AssertTrue(failed, "stopped at migration " + version);
                AssertEqual(reached, Version(await stopped.QueryStringsAsync("SELECT MAX(version) FROM schema_migrations", ct).ConfigureAwait(false)), "what came before migration " + version + " stays");

                // Until a migration of 2.0 is recorded, every start compares the database with its backup, and the stop itself is a difference.
                if (reached > MigrationBackupService.LastSchemaVersionBefore20 && backups == 0) backups = Backups(directory);
                AssertTrue(await stopped.CountAsync("personas", ct).ConfigureAwait(false) > 0, "nothing is dropped before the end");
                await SetStopAsync(stopped, null, ct).ConfigureAwait(false);
                reached = version;
            }

            await MigrateAsync(stopped, directory, ct).ConfigureAwait(false);
            await AssertSameAsync(_Straight, stopped, "after a stop at each of " + versions.Count + " migrations", ct).ConfigureAwait(false);
            AssertEqual(backups, Backups(directory), "no start after the first migration of 2.0 took another backup");
        }

        private async Task StopAtEachDropAsync(CancellationToken ct)
        {
            string directory = Path.Combine(_WorkDir, "drops");
            using IsolatedTestDatabase database = await _Small!.CopyAsync("drops", directory, ct).ConfigureAwait(false);
            await database.QueryStringsAsync("CREATE TABLE test_parent (id TEXT PRIMARY KEY)", ct).ConfigureAwait(false);
            await database.QueryStringsAsync("CREATE TABLE test_child (id TEXT PRIMARY KEY, parent_id TEXT REFERENCES test_parent(id))", ct).ConfigureAwait(false);
            await database.QueryStringsAsync("INSERT INTO test_parent (id) VALUES ('p')", ct).ConfigureAwait(false);
            await database.QueryStringsAsync("INSERT INTO test_child (id, parent_id) VALUES ('c', 'p')", ct).ConfigureAwait(false);
            string? migrated = null;
            int pending = 0;
            for (int k = 0; k <= SchemaRemovals.All.Count; k++)
            {
                List<SchemaRemoval> plan = SchemaRemovals.All.ToList();
                plan.Insert(k, SchemaRemoval.OfTable("test_parent", "AG-11.8", "It cannot be dropped: another table refers to it.", "Nothing."));
                bool failed = false;
                try { await MigrateAsync(database, directory, ct, new SchemaPlan(plan)).ConfigureAwait(false); }
                catch (Exception ex) when (ex is DbException || ex is InvalidOperationException) { failed = true; }
                AssertTrue(failed, "stopped at drop " + k);
                string now = String.Join("\n", await database.SnapshotSchemaAsync(ct).ConfigureAwait(false));
                migrated ??= now;
                AssertEqual(migrated, now, "none of the " + k + " drops before it stayed");
                using DatabaseDriver driver = Driver(database);
                int left = (await driver.GetPendingRemovalsAsync(ct).ConfigureAwait(false)).Count;
                if (k == 0) pending = left;
                AssertTrue(left >= 20 && left == pending, "every drop is still to do: " + left + " of " + pending);
            }

            await database.QueryStringsAsync("DROP TABLE test_child", ct).ConfigureAwait(false);
            await database.QueryStringsAsync("DROP TABLE test_parent", ct).ConfigureAwait(false);
            await MigrateAsync(database, directory, ct).ConfigureAwait(false);
            await AssertSameAsync(_Straight!, database, "after a stop at each drop", ct).ConfigureAwait(false);
        }

        private async Task KillAsync(CancellationToken ct)
        {
            string directory = Path.Combine(_WorkDir, "killed");
            using IsolatedTestDatabase killed = await _Large!.CopyAsync("killed", directory, ct).ConfigureAwait(false);
            ArmadaSettings settings = SettingsFor(killed, directory);
            List<int> versions = Versions(killed);
            foreach (int version in new[] { PersonaMoveSchema.Version, SystemTenantMoveSchema.Version, SignalCarrySchema.Version })
            {
                await HoldAsync(killed, version, ct).ConfigureAwait(false);
                using UpgradeAdmiralProcess process = await UpgradeAdmiralProcess.StartAsync(settings, version).ConfigureAwait(false);
                await ReleaseAsync(killed, ct).ConfigureAwait(false);
                int reached = (int)Int64.Parse((await killed.QueryStringsAsync("SELECT MAX(version) FROM schema_migrations;", ct).ConfigureAwait(false)).Single(), CultureInfo.InvariantCulture);
                AssertEqual(versions.Where(v => v < version).Max(), reached, "killed after the migration before " + version + " was recorded, and before " + version + " was");
                AssertTrue(await killed.CountAsync("personas", ct).ConfigureAwait(false) > 0, "killed at migration " + version + ", and nothing was dropped");
                SqliteConnection.ClearAllPools();
            }

            using (UpgradeAdmiralProcess process = await UpgradeAdmiralProcess.StartAsync(settings).ConfigureAwait(false))
            {
                using DatabaseDriver driver = Driver(killed);
                AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct).ConfigureAwait(false)).Count, "every drop was made");
                AssertEqual(UpgradeReportStatusEnum.Completed, (await driver.UpgradeReports.ReadLatestAsync(ct).ConfigureAwait(false))!.Status);
            }

            await AssertCarriedAsync(killed, _Before, ct).ConfigureAwait(false);
            AssertEqual(String.Join("\n", await _Upgraded!.SnapshotSchemaAsync(ct).ConfigureAwait(false)), String.Join("\n", await killed.SnapshotSchemaAsync(ct).ConfigureAwait(false)), "the same schema");
        }

        /// <summary>
        /// Keep one migration from ending: recording it waits for as long as the Admiral lives. The kill comes from a line the
        /// Admiral prints, and on a fast disk the migration could be over before the line is read.
        /// </summary>
        private static async Task HoldAsync(IsolatedTestDatabase database, int version, CancellationToken ct)
        {
            string when = "WHEN (NEW.version = " + version + ")";
            await database.QueryStringsAsync(database.Type == DatabaseTypeEnum.Sqlite
                ? "CREATE TRIGGER " + _Hold + " BEFORE INSERT ON schema_migrations " + when + " BEGIN SELECT (WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n) SELECT COUNT(*) FROM n); END;"
                : "CREATE FUNCTION " + _Hold + "() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN PERFORM pg_sleep(3600); RETURN NEW; END $$;"
                    + " CREATE TRIGGER " + _Hold + " BEFORE INSERT ON schema_migrations FOR EACH ROW " + when + " EXECUTE FUNCTION " + _Hold + "();", ct).ConfigureAwait(false);
        }

        private static async Task ReleaseAsync(IsolatedTestDatabase database, CancellationToken ct)
        {
            if (database.Type == DatabaseTypeEnum.Sqlite)
            {
                await database.QueryStringsAsync("DROP TRIGGER " + _Hold + ";", ct).ConfigureAwait(false);
                return;
            }

            // The server does not notice that the client of a sleeping session is gone. Ending the session rolls its work back.
            await database.QueryStringsAsync("SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = current_database() AND pid <> pg_backend_pid();", ct).ConfigureAwait(false);
            await database.QueryStringsAsync("DROP TRIGGER " + _Hold + " ON schema_migrations; DROP FUNCTION " + _Hold + "();", ct).ConfigureAwait(false);
        }

        private async Task PhasesAsync(CancellationToken ct)
        {
            string directory = Path.Combine(_WorkDir, "phases");
            using IsolatedTestDatabase phased = await _Small!.CopyAsync("phases", directory, ct).ConfigureAwait(false);
            List<int> versions = Versions(phased);
            List<SchemaRemoval> done = new List<SchemaRemoval>();
            for (int phase = 0; phase < _Phases.Length; phase++)
            {
                int next = versions.FirstOrDefault(v => v > _PhaseEnds[phase]);
                List<SchemaRemoval> removals = SchemaRemovals.All.Where(r => r.Item.StartsWith(_Phases[phase], StringComparison.Ordinal)).ToList();
                if (next == 0)
                {
                    await MigrateAsync(phased, directory, ct).ConfigureAwait(false);
                    break;
                }

                await SetStopAsync(phased, next, ct).ConfigureAwait(false);
                using (DatabaseDriver driver = Driver(phased, directory))
                    await AssertThrowsAsync<DbException>(() => driver.InitializeAsync(ct), "the end of phase " + _Phases[phase]).ConfigureAwait(false);
                await SetStopAsync(phased, null, ct).ConfigureAwait(false);
                using (DbConnection connection = phased.Type == DatabaseTypeEnum.Postgresql ? new NpgsqlConnection(phased.ConnectionString) : new SqliteConnection("Data Source=" + phased.SqlitePath + ";Foreign Keys=True;Pooling=False"))
                {
                    await connection.OpenAsync(ct).ConfigureAwait(false);
                    using DbTransaction transaction = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
                    await SchemaClosingPhase.RunAsync(new SchemaStepContext(connection, transaction, phased.Type) { Secrets = new SecretProtector(MasterKeyProvider.ForSettings(SettingsFor(phased, directory))) }, removals, ct).ConfigureAwait(false);
                    await transaction.CommitAsync(ct).ConfigureAwait(false);
                }

                done.AddRange(removals);
            }

            AssertTrue(done.Count > 20, "the drops were made phase by phase");
            AssertEqual(String.Join("\n", await _Straight!.SnapshotSchemaAsync(ct).ConfigureAwait(false)), String.Join("\n", await phased.SnapshotSchemaAsync(ct).ConfigureAwait(false)), "the same schema as in one run");
            AssertEqual(await FingerprintAsync(_Straight!, ct).ConfigureAwait(false), await FingerprintAsync(phased, ct).ConfigureAwait(false), "the same rows as in one run");
        }

        private async Task BackupAsync(CancellationToken ct)
        {
            if (_Upgraded!.Type != DatabaseTypeEnum.Sqlite) return;
            string folder = Directory.GetDirectories(Path.Combine(_UpgradedDir, "backups"), "upgrade-2.0-*").Single();
            string copy = Path.Combine(folder, "armada.db");
            string before = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(copy, ct).ConfigureAwait(false)));
            using (InProcessArmadaServer server = await ServeAsync().ConfigureAwait(false))
            {
                for (int restart = 0; restart < 3; restart++)
                {
                    server.Stop();
                    await server.StartAgainAsync().ConfigureAwait(false);
                }
            }

            AssertEqual(folder, Directory.GetDirectories(Path.Combine(_UpgradedDir, "backups"), "upgrade-2.0-*").Single(), "the one backup is still there");
            AssertEqual(before, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(copy, ct).ConfigureAwait(false))), "unchanged");
            using SqliteConnection connection = new SqliteConnection("Data Source=" + copy + ";Mode=ReadOnly;Pooling=False");
            await connection.OpenAsync(ct).ConfigureAwait(false);
            AssertEqual("ok", await ScalarAsync(connection, "PRAGMA integrity_check", ct).ConfigureAwait(false));
            foreach (KeyValuePair<string, long> table in _Before)
                AssertEqual(table.Value.ToString(CultureInfo.InvariantCulture), await ScalarAsync(connection, "SELECT COUNT(*) FROM " + table.Key, ct).ConfigureAwait(false), "the backup holds " + table.Key);
        }

        private async Task RestoreAsync(CancellationToken ct)
        {
            if (_BackupZip == null) return;
            string directory = Path.Combine(_WorkDir, "restored");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(directory, "armada.db") };
            using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(directory, database).ConfigureAwait(false))
            {
                using ByteArrayContent body = new ByteArrayContent(_BackupZip);
                using HttpResponseMessage answer = await server.Client.PostAsync("/api/v1/restore", body, ct).ConfigureAwait(false);
                AssertTrue(answer.IsSuccessStatusCode, "restored: " + await answer.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                server.Stop();
            }

            SqliteConnection.ClearAllPools();
            string path = Path.Combine(directory, "settings.json");
            string old = Directory.GetFiles(directory, "settings.json" + ClearTextCopies.SettingsCopyMarker + "*").Single();
            AssertContains("maxEscalations", await File.ReadAllTextAsync(old, ct).ConfigureAwait(false), "the backup brought the settings file of the old release");
            string moved = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
            AssertTrue(moved.Contains("maxTierUps", StringComparison.Ordinal) && !moved.Contains("maxEscalations", StringComparison.Ordinal), "and the restore moved its renamed settings");
            ArmadaSettings settings = await ArmadaSettings.LoadAsync(path).ConfigureAwait(false);
            AssertEqual(3600, settings.HeartbeatIntervalSeconds, "its settings are read");
            settings.DataDirectory = directory;
            settings.Database = database;
            settings.DatabasePath = database.Filename;
            settings.LogDirectory = Path.Combine(directory, "logs");
            settings.DocksDirectory = Path.Combine(directory, "docks");
            settings.ReposDirectory = Path.Combine(directory, "repos");
            settings.UsageCapture.Enabled = false;
            settings.Rest.Hostname = "127.0.0.1";
            using (UpgradeAdmiralProcess process = await UpgradeAdmiralProcess.StartAsync(settings).ConfigureAwait(false)) { }
            using IsolatedTestDatabase restored = await OpenAsync(database, directory, ct).ConfigureAwait(false);
            AssertEqual(1, Directory.GetDirectories(Path.Combine(directory, "backups"), "upgrade-2.0-*").Length, "the restored database was backed up before it was upgraded");
            List<string> schema = await restored.SnapshotSchemaAsync(ct).ConfigureAwait(false);
            AssertEqual(String.Join("\n", await _Straight!.SnapshotSchemaAsync(ct).ConfigureAwait(false)), String.Join("\n", schema), "the schema of any other upgrade");
            foreach (string table in new[] { "missions", "conversations", "conversation_messages", "stage_outcomes", "voyages" })
                AssertEqual(await _Straight!.CountAsync(table, ct).ConfigureAwait(false), await restored.CountAsync(table, ct).ConfigureAwait(false), table + " after the restore");
        }

        private static async Task<IsolatedTestDatabase> OpenAsync(DatabaseSettings database, string directory, CancellationToken ct)
        {
            SqliteConnection.ClearAllPools();
            string copy = Path.Combine(directory, "copy");
            Directory.CreateDirectory(copy);
            IsolatedTestDatabase opened = await IsolatedTestDatabase.CreateAsync("restored", copy, ct).ConfigureAwait(false);
            File.Copy(database.Filename, opened.SqlitePath!, true);
            foreach (string end in new[] { "-wal", "-shm" })
            {
                if (File.Exists(database.Filename + end)) File.Copy(database.Filename + end, opened.SqlitePath + end, true);
            }

            return opened;
        }

        private Task CleanupAsync(CancellationToken ct)
        {
            foreach (IsolatedTestDatabase? database in new[] { _Large, _Small, _Upgraded, _Straight }) database?.Dispose();
            TestTemp.TryDelete(_WorkDir);
            return Task.CompletedTask;
        }

        private static async Task<string> ScalarAsync(SqliteConnection connection, string sql, CancellationToken ct)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            return Convert.ToString(await command.ExecuteScalarAsync(ct).ConfigureAwait(false), CultureInfo.InvariantCulture) ?? "";
        }

        private static async Task AssertSameAsync(IsolatedTestDatabase expected, IsolatedTestDatabase actual, string when, CancellationToken ct)
        {
            AssertEqual(String.Join("\n", await expected.SnapshotSchemaAsync(ct).ConfigureAwait(false)), String.Join("\n", await actual.SnapshotSchemaAsync(ct).ConfigureAwait(false)), "the schema " + when);
            AssertEqual(await FingerprintAsync(expected, ct).ConfigureAwait(false), await FingerprintAsync(actual, ct).ConfigureAwait(false), "the rows " + when);
            using DatabaseDriver first = Driver(expected);
            using DatabaseDriver second = Driver(actual);
            AssertEqual(Describe((await first.UpgradeReports.ReadLatestAsync(ct).ConfigureAwait(false))!), Describe((await second.UpgradeReports.ReadLatestAsync(ct).ConfigureAwait(false))!), "the report " + when);
            AssertEqual(1L, await actual.CountAsync("upgrade_reports", ct).ConfigureAwait(false), "one report");
        }

        // A start after the tokens were hashed no longer warns that the default one works, and finds the table that migration
        // 155 made for a moment among what is still to drop.
        private static string Describe(UpgradeReport report)
        {
            return report.Status + "\n" + String.Join("\n", report.Detail.Counts.Where(c => c.Count > 0).Select(c => c.Name + " " + c.Count).Concat(report.Detail.Dropped.Where(d => d != "table tenant_create_requests"))
                .Concat(report.Detail.Findings.Where(f => f.Kind != UpgradeFindingKindEnum.DefaultCredential).Select(f => f.Subject + " " + f.Count)).OrderBy(l => l, StringComparer.Ordinal));
        }

        // The rows of every table, and the values the upgrade wrote into the tables where it changed the most.
        private static async Task<string> FingerprintAsync(IsolatedTestDatabase database, CancellationToken ct)
        {
            List<string> lines = new List<string>();
            foreach (string table in (await database.SnapshotSchemaAsync(ct).ConfigureAwait(false)).Where(l => l.Contains('.') && !l.StartsWith("index:", StringComparison.Ordinal) && !l.StartsWith("fk:", StringComparison.Ordinal)).Select(l => l.Split('.')[0]).Distinct())
                lines.Add(table + " " + await database.CountAsync(table, ct).ConfigureAwait(false));
            foreach (string sql in new[]
            {
                "SELECT 'mission ' || id || ' ' || tenant_id || ' ' || employee_id || ' ' || employee_name || ' ' || duty || ' ' || COALESCE(captain_target_source, '') || COALESCE(notes_json, '') FROM missions",
                "SELECT 'employee ' || id || ' ' || tenant_id || ' ' || name || ' ' || COALESCE(prompt_template_name, '') || ' ' || COALESCE(handle, '') FROM employees",
                "SELECT 'stage ' || id || ' ' || employee_id || ' ' || employee_name || ' ' || duty FROM pipeline_stages WHERE id LIKE 'pps_scale_%'",
                "SELECT 'conversation ' || id || ' ' || tenant_id || ' ' || user_id || ' ' || message_count FROM conversations",
                "SELECT 'message ' || id || ' ' || conversation_id || ' ' || sequence FROM conversation_messages",
                "SELECT 'captain ' || id || ' ' || tenant_id || ' ' || name || ' ' || state || ' ' || COALESCE(runtime_options_json, '') || ' ' || COALESCE(cli_permission_policy, '') FROM captains",
                "SELECT 'credential ' || id || ' ' || tenant_id || ' ' || name FROM credentials",
                "SELECT 'proposal ' || id || ' ' || status FROM proposals",
                "SELECT 'event ' || id || ' ' || tenant_id || ' ' || event_type FROM events WHERE id LIKE 'evt_sig_%'"
            }) lines.AddRange(await database.QueryStringsAsync(sql, ct).ConfigureAwait(false));
            lines.Sort(StringComparer.Ordinal);
            return String.Join("\n", lines);
        }

        private static async Task MigrateAsync(IsolatedTestDatabase database, string directory, CancellationToken ct, SchemaPlan? plan = null)
        {
            ArmadaSettings settings = SettingsFor(database, directory);
            using DatabaseDriver driver = Driver(database);
            if (plan != null) driver.SchemaPlan = plan;
            await new MigrationBackupService(settings, Quiet(), null, _ => null).MigrateAsync(driver, ct).ConfigureAwait(false);
        }

        // Makes the insert of this version into schema_migrations fail, which is the last thing a migration does.
        private static async Task SetStopAsync(IsolatedTestDatabase database, int? version, CancellationToken ct)
        {
            if (database.Type == DatabaseTypeEnum.Postgresql)
                await database.QueryStringsAsync(version == null ? "ALTER TABLE schema_migrations DROP CONSTRAINT " + _Stop : "ALTER TABLE schema_migrations ADD CONSTRAINT " + _Stop + " CHECK (version < " + version + ")", ct).ConfigureAwait(false);
            else
                await database.QueryStringsAsync(version == null ? "DROP TRIGGER " + _Stop : "CREATE TRIGGER " + _Stop + " BEFORE INSERT ON schema_migrations WHEN NEW.version = " + version + " BEGIN SELECT RAISE(ABORT, 'interrupted'); END", ct).ConfigureAwait(false);
        }

        private static int Backups(string directory)
        {
            string root = Path.Combine(directory, "backups");
            return Directory.Exists(root) ? Directory.GetDirectories(root, "upgrade-2.0-*").Length : 0;
        }

        private static int Version(List<string> value)
        {
            return Int32.Parse(value.Single(), CultureInfo.InvariantCulture);
        }

        private static List<int> Versions(IsolatedTestDatabase database)
        {
            using DatabaseDriver driver = Driver(database);
            return driver.GetMigrationsForVerification().Select(m => m.Version).ToList();
        }

        private static ArmadaSettings SettingsFor(IsolatedTestDatabase database, string directory)
        {
            Directory.CreateDirectory(directory);
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = directory, Database = database.Settings };
            settings.SettingsFilePath = Path.Combine(directory, "settings.json");
            settings.LogDirectory = Path.Combine(directory, "logs");
            settings.DocksDirectory = Path.Combine(directory, "docks");
            settings.ReposDirectory = Path.Combine(directory, "repos");
            settings.UsageCapture.Enabled = false;
            settings.HeartbeatIntervalSeconds = 300;
            settings.Rest.Hostname = "127.0.0.1";
            if (database.Type == DatabaseTypeEnum.Sqlite) settings.DatabasePath = database.SqlitePath!;
            else settings.Database.ConfirmedBackupForSchemaVersion = Versions(database).Max();
            return settings;
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase database, string? directory = null)
        {
            DatabaseDriver driver = DatabaseDriverFactory.Create(database.Settings, Quiet());
            if (directory != null) driver.Secrets = new SecretProtector(MasterKeyProvider.ForSettings(SettingsFor(database, directory)));
            return driver;
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            bool skip = String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(BaselineArmadaProcess.HostPathEnvVar));
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { TestTags.Positive, TestTags.EndToEnd, TestTags.Database }, skip: skip,
                skipReason: skip ? "Set " + BaselineArmadaProcess.HostPathEnvVar + " (scripts/common/run-upgrade-test.sh builds the baseline and sets it)." : null);
        }

        #endregion
    }
}
