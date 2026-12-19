namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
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
    /// AG-1.9: what 1.8.0 stored under the names 2.0 changed. Columns that hold a value are rewritten by migration 165;
    /// records of what was written then are read in both forms; the settings file is moved once.
    /// </summary>
    public sealed class StoredShapesSuite : IArmadaTestSuite
    {
        private const string _Suite = "Database.StoredShapes";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(_Suite, "Stored names of 1.8.0 (AG-1.9)", new List<TestCaseDescriptor>
            {
                Case("columns_are_rewritten", "Every column that holds a renamed value is rewritten, a second run changes nothing, and other values stay", ColumnsAsync),
                Case("push_category_is_rewritten", "A device that chose the proposals of Ask Armada keeps the choice under the new name, and a second run changes nothing", PushCategoryAsync),
                Case("event_types_read_in_both_forms", "A filter on the new event type also finds the events stored under the old one", EventTypesAsync),
                Case("payloads_read_in_both_forms", "Papercuts, stage checks, recovery verdicts, evaluation reports and black box records of 1.8.0 read under the new names", PayloadsAsync),
                Case("settings_move_once", "The renamed settings keys and values are moved, the old file is kept as a copy, and a moved file is left alone", SettingsAsync)
            });
        }

        private static async Task ColumnsAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("storedshapes", token: ct);
            using (DatabaseDriver db = Driver(isolated))
            {
                await db.InitializeAsync(ct);
                if (await db.Tenants.ReadAsync(Constants.DefaultTenantId, ct) == null) await db.Tenants.CreateAsync(new TenantMetadata("Default") { Id = Constants.DefaultTenantId }, ct);
                await db.Pipelines.CreateAsync(new Pipeline("shapes") { TenantId = Constants.DefaultTenantId, Stages = new List<PipelineStage> { new PipelineStage(1, "Worker") } }, ct);
            }

            await InsertAsync(isolated, "captain_selection_policy_revisions", ct);
            foreach (string table in EmployeeValuesDataStep.Renames.Select(r => r.Table).Distinct().Where(t => t != "pipeline_stages")) await InsertAsync(isolated, table, ct);
            foreach (StoredValueRename rename in EmployeeValuesDataStep.Renames)
                await isolated.QueryStringsAsync("UPDATE " + rename.Table + " SET " + rename.Column + " = '" + Sample(rename, rename.Before) + "'", ct);
            await isolated.QueryStringsAsync("UPDATE missions SET employee_name = 'Test Engineer', duty = NULL", ct);

            for (int run = 0; run < 2; run++)
            {
                using (DatabaseDriver db = Driver(isolated, 901 + run)) await db.InitializeAsync(ct);
                foreach (StoredValueRename rename in EmployeeValuesDataStep.Renames)
                {
                    List<string> values = await isolated.QueryStringsAsync("SELECT DISTINCT " + rename.Column + " FROM " + rename.Table, ct);
                    AssertEqual(Sample(rename, rename.After), String.Join("|", values), rename.Table + "." + rename.Column + " run " + run);
                }
                AssertEqual("Test", String.Join("|", await isolated.QueryStringsAsync("SELECT duty FROM missions", ct)), "the duty follows from the name");
            }

            await isolated.QueryStringsAsync("UPDATE missions SET captain_target_source = 'Mission'", ct);
            using (DatabaseDriver db = Driver(isolated, 903)) await db.InitializeAsync(ct);
            AssertEqual("Mission", (await isolated.QueryStringsAsync("SELECT captain_target_source FROM missions", ct)).Single(), "another value stays");
        }

        private static async Task PushCategoryAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("pushcategory", token: ct);
            using (DatabaseDriver db = Driver(isolated)) await db.InitializeAsync(ct);
            await InsertAsync(isolated, "push_devices", ct);
            await isolated.QueryStringsAsync("UPDATE push_devices SET categories = '[\"AskProposal\",\"CliPermission\"]'", ct);
            for (int run = 0; run < 2; run++)
            {
                using (DatabaseDriver db = Driver(isolated, 901 + run, new ConversationValuesDataStep())) await db.InitializeAsync(ct);
                AssertEqual("[\"Proposal\",\"CliPermission\"]", (await isolated.QueryStringsAsync("SELECT categories FROM push_devices", ct)).Single(), "run " + run);
            }
        }

        private static async Task EventTypesAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("storedevents", token: ct);
            using DatabaseDriver db = Driver(isolated);
            await db.InitializeAsync(ct);
            foreach (string type in new[] { "mission.escalated", "mission.tiered_up", "mission.stage_escalated_for_time", "mission.failed" })
                await db.Events.CreateAsync(new ArmadaEvent(type, type) { TenantId = Constants.DefaultTenantId }, ct);
            AssertEqual(2, (await db.Events.EnumerateByTypeAsync("mission.tiered_up", 10, ct)).Count);
            EnumerationResult<ArmadaEvent> found = await db.Events.EnumerateAsync(new EnumerationQuery { EventType = "mission.stage_tiered_up_for_time" }, ct);
            AssertEqual("mission.stage_escalated_for_time", found.Objects.Single().EventType, "an event keeps the type it was stored with");
            AssertEqual(1L, found.TotalRecords);
        }

        private static async Task PayloadsAsync(CancellationToken ct)
        {
            ArmadaEvent papercut = new ArmadaEvent(PapercutParser.EventType, "papercut") { Payload = "{\"title\":\"Slow restore\",\"persona\":\"Worker\"}" };
            AssertEqual("Worker", PapercutService.TryFromEvent(papercut)!.EmployeeName);

            ArmadaEvent check = new ArmadaEvent(StageCheckEvents.EventType, "check") { Payload = "{\"status\":\"Skipped\",\"reason\":\"ReviewPersona\"}" };
            AssertEqual(StageCheckReasonEnum.ReviewEmployee, StageCheckEvents.Read(check)!.Reason);

            JsonSerializerOptions options = StoredNames.Accept(new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = { new JsonStringEnumConverter() } });
            StageTimeEventPayload time = JsonSerializer.Deserialize<StageTimeEventPayload>("{\"action\":\"Escalate\",\"stageBudgetSource\":\"Persona\",\"overrunAction\":\"RerouteThenEscalate\"}", options)!;
            AssertEqual(WorkRecoveryActionEnum.TierUp, time.Action);
            AssertEqual(StageTimeSourceEnum.Employee, time.StageBudgetSource);
            AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, time.OverrunAction);
            MissionAttemptChange change = JsonSerializer.Deserialize<MissionAttemptChange>("{\"persona\":\"Judge\",\"escalationCount\":2,\"escalatedFromModel\":\"qwen3.8\"}", options)!;
            AssertEqual("Judge 2 qwen3.8", change.EmployeeName + " " + change.TierUpCount + " " + change.TieredUpFromModel);
            AssertContains("\"tierUpCount\":2", JsonSerializer.Serialize(change, options), "written under the new name");
            AssertFalse(JsonSerializer.Serialize(change, options).Contains("escalat", StringComparison.OrdinalIgnoreCase), "and not under the old one");

            ModelEvaluationReport report = ModelEvaluationReport.FromJson("{\"personas\":[\"Worker\"],\"personaOutcomes\":[{\"persona\":\"Worker\"}]}")!;
            AssertEqual("Worker", report.Employees.Single());
            AssertEqual("Worker", report.EmployeeOutcomes.Single().EmployeeName);

            string record = JsonSerializer.Serialize(new BlackBoxRecord { Subject = new BlackBoxSubject { EmployeeName = "Judge" } }, BlackBoxJson.Options);
            string before = record.Replace("\"employeeName\"", "\"persona\"", StringComparison.Ordinal);
            AssertTrue(before != record, "the sample has the old name");
            AssertEqual("Judge", BlackBoxJson.DeserializeRecord(System.Text.Encoding.UTF8.GetBytes(before)).Subject!.EmployeeName);
            await Task.CompletedTask;
        }

        private static async Task SettingsAsync(CancellationToken ct)
        {
            string directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "armada_shapes_" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);
            try
            {
                string path = System.IO.Path.Combine(directory, "settings.json");
                string old = "{\"maxEscalations\":4,\"escalateOnOpenEndpointBreaker\":true,\"stageOverrunAction\":\"RerouteThenEscalate\",\"push\":{\"categories\":[\"MissionEscalated\",\"AskProposal\"]},\"ask\":{\"historyTurns\":33,\"captainAutoApprove\":true},\"retention\":{\"askThreadArchiveAfterDays\":12,\"askThreadDeleteAfterDays\":34},\"modelAlerts\":{\"thresholds\":{\"overrides\":[{\"persona\":\"Judge\",\"escalationsInARow\":5}]}}}";
                await System.IO.File.WriteAllTextAsync(path, old, ct);
                AssertEqual(4, (await ArmadaSettings.LoadAsync(path).ConfigureAwait(false)).MaxTierUps);
                AssertEqual(old, await System.IO.File.ReadAllTextAsync(path, ct), "a client leaves the file to the Admiral that still runs the old version");
                ArmadaSettings settings = await ArmadaSettings.LoadAndUpgradeAsync(path).ConfigureAwait(false);
                AssertEqual(4, settings.MaxTierUps);
                AssertTrue(settings.TierUpOnOpenEndpointBreaker, "breaker setting");
                AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, settings.StageOverrunAction);
                AssertEqual("Judge", settings.ModelAlerts.Thresholds.Overrides.Single().Employee);
                AssertEqual((int?)5, settings.ModelAlerts.Thresholds.Overrides.Single().TierUpsInARow);
                AssertEqual(33, settings.Executives.HistoryTurns);
                AssertEqual(CliPermissionPolicyEnum.Bypass, settings.Permissions.TurnDefaultPolicy, "the captain switch of Ask became the default policy of a turn");
                AssertEqual("12 34", settings.Retention.ConversationArchiveAfterDays + " " + settings.Retention.ConversationDeleteAfterDays);
                AssertTrue(settings.Push.Categories.Contains(PushCategoryEnum.Proposal), "the push category");
                string copy = System.IO.Directory.GetFiles(directory, "*" + ClearTextCopies.SettingsCopyMarker + "*").Single();
                AssertEqual(old, await System.IO.File.ReadAllTextAsync(copy, ct), "the copy is the old file");
                string moved = await System.IO.File.ReadAllTextAsync(path, ct);
                foreach (string gone in new[] { "maxEscalations", "escalateOnOpen", "RerouteThenEscalate", "MissionEscalated", "\"persona\"", "escalationsInARow", "\"ask\"", "askThread", "AskProposal" }) AssertFalse(moved.Contains(gone, StringComparison.OrdinalIgnoreCase), gone + " is gone");
                await ArmadaSettings.LoadAndUpgradeAsync(path).ConfigureAwait(false);
                AssertEqual(1, System.IO.Directory.GetFiles(directory, "*" + ClearTextCopies.SettingsCopyMarker + "*").Length, "moved once");
            }
            finally
            {
                System.IO.Directory.Delete(directory, true);
            }
        }

        private static string Sample(StoredValueRename rename, string value)
        {
            return rename.Within ? "[{" + (value.StartsWith('"') && value.Contains(':') ? value : "\"v\":" + (value.StartsWith('"') ? value : "\"" + value + "\"")) + "}]" : value;
        }

        // One row with a value in each column the table requires.
        private static async Task InsertAsync(IsolatedTestDatabase isolated, string table, CancellationToken ct)
        {
            List<string> columns = await isolated.QueryStringsAsync(isolated.Type == DatabaseTypeEnum.Sqlite
                ? "SELECT name || '|' || lower(type) FROM pragma_table_info('" + table + "') WHERE \"notnull\" = 1 OR pk > 0"
                : "SELECT column_name || '|' || data_type FROM information_schema.columns WHERE table_schema = 'public' AND table_name = '" + table + "' AND is_nullable = 'NO'", ct);
            List<string> values = new List<string>();
            foreach (string column in columns)
            {
                string type = column.Split('|')[1];
                if (column.StartsWith("tenant_id|", StringComparison.Ordinal)) values.Add("'" + Constants.DefaultTenantId + "'");
                else if (column.Split('|')[0].EndsWith("_utc", StringComparison.Ordinal)) values.Add("'2026-12-01 00:00:00'");
                else if (type == "boolean") values.Add("FALSE");
                else if (type.Contains("int") || type.Contains("real") || type.Contains("double") || type.Contains("numeric")) values.Add("1");
                else values.Add("'x'");
            }

            await isolated.QueryStringsAsync("INSERT INTO " + table + " (" + String.Join(", ", columns.Select(c => c.Split('|')[0])) + ") VALUES (" + String.Join(", ", values) + ")", ct);
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, int? version = null, ISchemaDataStep? step = null)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, logging);
            if (version.HasValue)
                driver.SchemaPlan = new SchemaPlan(Array.Empty<SchemaRemoval>(), new[] { new SchemaMigrationDefinition(version.Value, "Test rename").DataStep(step ?? new EmployeeValuesDataStep()) });
            return driver;
        }

        private static TestCaseDescriptor Case(string id, string name, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(_Suite, id, name, body, tags: new List<string> { TestTags.Positive, TestTags.Database });
        }
    }
}
