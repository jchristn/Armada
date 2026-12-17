namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// SQLite implementation of fleet action run persistence. Deleting a run also deletes its targets.
    /// </summary>
    public class FleetActionRunMethods : IFleetActionRunMethods
    {
        #region Private-Members

        private readonly string _ConnectionString;
        private readonly SqliteWriteGate _WriteGate;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public FleetActionRunMethods(SqliteDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            _ConnectionString = driver.ConnectionString;
            _WriteGate = driver.WriteGate;
        }
        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<FleetActionRun> CreateAsync(FleetActionRun run, CancellationToken token = default)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (String.IsNullOrEmpty(run.Id)) run.Id = Constants.IdGenerator.GenerateKSortable(Constants.FleetActionRunIdPrefix, 24);
            run.LastUpdateUtc = DateTime.UtcNow;

            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx, @"INSERT INTO fleet_action_runs
                    (id, tenant_id, user_id, action_id, action_name, kind, command_text, prompt_template, pipeline_id, employee_name, employee_id, duty, timeout_seconds, requires_clean_working_tree, concurrency, status, target_count, succeeded_count, failed_count, skipped_count, cancelled_count, started_utc, completed_utc, created_utc, last_update_utc, approval_options_json, command_windows, output_parser, scan_source_action_key, applicability_command, applicability_command_windows, mission_mode, required_tools_json, requires_network, input_values_json, findings_count, inputs_json)
                    VALUES
                    (@id, @tenant_id, @user_id, @action_id, @action_name, @kind, @command_text, @prompt_template, @pipeline_id, @employee_name, @employee_id, @duty, @timeout_seconds, @requires_clean_working_tree, @concurrency, @status, @target_count, @succeeded_count, @failed_count, @skipped_count, @cancelled_count, @started_utc, @completed_utc, @created_utc, @last_update_utc, @approval_options_json, @command_windows, @output_parser, @scan_source_action_key, @applicability_command, @applicability_command_windows, @mission_mode, @required_tools_json, @requires_network, @input_values_json, @findings_count, @inputs_json);",
                    cmd => Bind(cmd, run), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);

            return run;
        }

        /// <inheritdoc />
        public async Task<FleetActionRun?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<FleetActionRun> results = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM fleet_action_runs WHERE id = @id;",
                cmd => SqliteCommandHelper.Add(cmd, "@id", id),
                FromReader, token).ConfigureAwait(false);
            return results.Count > 0 ? results[0] : null;
        }

        /// <inheritdoc />
        public async Task<FleetActionRun?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<FleetActionRun> results = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM fleet_action_runs WHERE tenant_id = @tenant_id AND id = @id;",
                cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqliteCommandHelper.Add(cmd, "@id", id);
                },
                FromReader, token).ConfigureAwait(false);
            return results.Count > 0 ? results[0] : null;
        }

        /// <inheritdoc />
        public async Task<FleetActionRun> UpdateAsync(FleetActionRun run, CancellationToken token = default)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (String.IsNullOrEmpty(run.Id)) throw new ArgumentException("Run identifier is required.", nameof(run));
            run.LastUpdateUtc = DateTime.UtcNow;

            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx, @"UPDATE fleet_action_runs SET
                    tenant_id = @tenant_id, user_id = @user_id, action_id = @action_id, action_name = @action_name,
                    kind = @kind, command_text = @command_text, prompt_template = @prompt_template,
                    pipeline_id = @pipeline_id, employee_name = @employee_name, employee_id = @employee_id, duty = @duty, timeout_seconds = @timeout_seconds,
                    requires_clean_working_tree = @requires_clean_working_tree, concurrency = @concurrency,
                    status = @status, target_count = @target_count, succeeded_count = @succeeded_count,
                    failed_count = @failed_count, skipped_count = @skipped_count, cancelled_count = @cancelled_count,
                    started_utc = @started_utc, completed_utc = @completed_utc, created_utc = @created_utc,
                    command_windows = @command_windows, output_parser = @output_parser, scan_source_action_key = @scan_source_action_key, applicability_command = @applicability_command, applicability_command_windows = @applicability_command_windows, mission_mode = @mission_mode, required_tools_json = @required_tools_json, requires_network = @requires_network, inputs_json = @inputs_json, input_values_json = @input_values_json, findings_count = @findings_count, last_update_utc = @last_update_utc, approval_options_json = @approval_options_json
                    WHERE id = @id;", cmd => Bind(cmd, run), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);

            return run;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM fleet_action_run_targets WHERE run_id = @id;", cmd => SqliteCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
                await SqliteCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM fleet_action_runs WHERE id = @id;", cmd => SqliteCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                Action<SqliteCommand> bind = cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqliteCommandHelper.Add(cmd, "@id", id);
                };
                await SqliteCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM fleet_action_run_targets WHERE tenant_id = @tenant_id AND run_id = @id;", bind, token).ConfigureAwait(false);
                await SqliteCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM fleet_action_runs WHERE tenant_id = @tenant_id AND id = @id;", bind, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<FleetActionRun>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (query == null) query = new EnumerationQuery();
            query.BindTo(tenantId);

            List<string> conditions = new List<string> { "tenant_id = @tenant_id" };
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            if (!String.IsNullOrEmpty(query.Status)) conditions.Add("status = @status");

            Action<SqliteCommand> bind = cmd =>
            {
                SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) SqliteCommandHelper.AddDate(cmd, "@created_after", query.CreatedAfter.Value);
                if (query.CreatedBefore.HasValue) SqliteCommandHelper.AddDate(cmd, "@created_before", query.CreatedBefore.Value);
                if (!String.IsNullOrEmpty(query.Status)) SqliteCommandHelper.Add(cmd, "@status", NormalizeStatus(query.Status!));
            };

            string where = " WHERE " + String.Join(" AND ", conditions);
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";

            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await SqliteCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM fleet_action_runs" + where + ";", bind, token).ConfigureAwait(false);
                List<FleetActionRun> rows = await SqliteCommandHelper.QueryAsync(conn,
                    "SELECT * FROM fleet_action_runs" + where + " ORDER BY created_utc " + direction + ", id " + direction + SqliteCommandHelper.Page(query.Offset, query.Limit) + ";",
                    bind, FromReader, token).ConfigureAwait(false);
                return EnumerationResult<FleetActionRun>.Create(query, rows, total);
            }
        }

        /// <inheritdoc />
        public async Task<List<FleetActionRun>> EnumerateUnfinishedAsync(CancellationToken token = default)
        {
            return await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM fleet_action_runs WHERE status IN (@pending, @running) ORDER BY created_utc ASC, id ASC;",
                cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@pending", FleetActionRunStatusEnum.Pending.ToString());
                    SqliteCommandHelper.Add(cmd, "@running", FleetActionRunStatusEnum.Running.ToString());
                },
                FromReader, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static string NormalizeStatus(string status)
        {
            return Enum.TryParse<FleetActionRunStatusEnum>(status, true, out FleetActionRunStatusEnum parsed) ? parsed.ToString() : status;
        }

        private static void Bind(SqliteCommand cmd, FleetActionRun run)
        {
            SqliteCommandHelper.Add(cmd, "@id", run.Id);
            SqliteCommandHelper.Add(cmd, "@tenant_id", run.TenantId);
            SqliteCommandHelper.Add(cmd, "@user_id", run.UserId);
            SqliteCommandHelper.Add(cmd, "@action_id", run.ActionId);
            SqliteCommandHelper.Add(cmd, "@action_name", run.ActionName);
            SqliteCommandHelper.Add(cmd, "@kind", run.Kind.ToString());
            SqliteCommandHelper.Add(cmd, "@command_text", run.CommandText);
            SqliteCommandHelper.Add(cmd, "@prompt_template", run.PromptTemplate);
            SqliteCommandHelper.Add(cmd, "@pipeline_id", run.PipelineId);
            SqliteCommandHelper.Add(cmd, "@approval_options_json", RunApprovalOptions.ToJson(run.ApprovalOptions));
            SqliteCommandHelper.Add(cmd, "@employee_name", run.EmployeeName);
            EmployeeColumns.Add(cmd, run.EmployeeId, run.EmployeeName, run.Duty);
            SqliteCommandHelper.Add(cmd, "@timeout_seconds", run.TimeoutSeconds);
            SqliteCommandHelper.Add(cmd, "@requires_clean_working_tree", run.RequiresCleanWorkingTree);
            SqliteCommandHelper.Add(cmd, "@concurrency", run.Concurrency);
            SqliteCommandHelper.Add(cmd, "@status", run.Status.ToString());
            SqliteCommandHelper.Add(cmd, "@target_count", run.TargetCount);
            SqliteCommandHelper.Add(cmd, "@succeeded_count", run.SucceededCount);
            SqliteCommandHelper.Add(cmd, "@failed_count", run.FailedCount);
            SqliteCommandHelper.Add(cmd, "@skipped_count", run.SkippedCount);
            SqliteCommandHelper.Add(cmd, "@cancelled_count", run.CancelledCount);
            SqliteCommandHelper.AddDate(cmd, "@started_utc", run.StartedUtc);
            SqliteCommandHelper.AddDate(cmd, "@completed_utc", run.CompletedUtc);
            SqliteCommandHelper.AddDate(cmd, "@created_utc", run.CreatedUtc);
            SqliteCommandHelper.Add(cmd, "@command_windows", run.CommandWindows);
            SqliteCommandHelper.Add(cmd, "@output_parser", run.OutputParser);
            SqliteCommandHelper.Add(cmd, "@scan_source_action_key", run.ScanSourceActionKey);
            SqliteCommandHelper.Add(cmd, "@applicability_command", run.ApplicabilityCommand);
            SqliteCommandHelper.Add(cmd, "@applicability_command_windows", run.ApplicabilityCommandWindows);
            SqliteCommandHelper.Add(cmd, "@mission_mode", run.MissionMode.ToString());
            SqliteCommandHelper.Add(cmd, "@required_tools_json", System.Text.Json.JsonSerializer.Serialize(run.RequiredTools));
            SqliteCommandHelper.Add(cmd, "@requires_network", run.RequiresNetwork ? 1 : 0);
            SqliteCommandHelper.Add(cmd, "@inputs_json", System.Text.Json.JsonSerializer.Serialize(run.Inputs));
            SqliteCommandHelper.Add(cmd, "@input_values_json", System.Text.Json.JsonSerializer.Serialize(run.InputValues));
            SqliteCommandHelper.Add(cmd, "@findings_count", run.FindingsCount);
            SqliteCommandHelper.AddDate(cmd, "@last_update_utc", run.LastUpdateUtc);
        }

        private static FleetActionRun FromReader(SqliteDataReader reader)
        {
            FleetActionRun run = new FleetActionRun();
            run.Id = reader["id"].ToString()!;
            run.TenantId = SqliteCommandHelper.ReadString(reader["tenant_id"]);
            run.UserId = SqliteCommandHelper.ReadString(reader["user_id"]);
            run.ActionId = SqliteCommandHelper.ReadString(reader["action_id"]);
            run.ActionName = SqliteCommandHelper.ReadString(reader["action_name"]) ?? String.Empty;
            run.Kind = SqliteCommandHelper.ReadEnum(reader["kind"], FleetActionKindEnum.Command);
            run.CommandText = SqliteCommandHelper.ReadString(reader["command_text"]);
            run.PromptTemplate = SqliteCommandHelper.ReadString(reader["prompt_template"]);
            run.PipelineId = SqliteCommandHelper.ReadString(reader["pipeline_id"]);
            run.ApprovalOptions = RunApprovalOptions.FromJson(SqliteCommandHelper.ReadString(reader["approval_options_json"]));
            run.EmployeeName = SqliteCommandHelper.ReadString(reader["employee_name"]);
            run.EmployeeId = EmployeeColumns.ReadId(reader);
            run.Duty = EmployeeColumns.ReadDuty(reader);
            run.TimeoutSeconds = SqliteCommandHelper.ReadInt(reader["timeout_seconds"], 300);
            run.RequiresCleanWorkingTree = SqliteCommandHelper.ReadBool(reader["requires_clean_working_tree"], true);
            run.Concurrency = SqliteCommandHelper.ReadInt(reader["concurrency"], 4);
            run.Status = SqliteCommandHelper.ReadEnum(reader["status"], FleetActionRunStatusEnum.Pending);
            run.TargetCount = SqliteCommandHelper.ReadInt(reader["target_count"], 0);
            run.SucceededCount = SqliteCommandHelper.ReadInt(reader["succeeded_count"], 0);
            run.FailedCount = SqliteCommandHelper.ReadInt(reader["failed_count"], 0);
            run.SkippedCount = SqliteCommandHelper.ReadInt(reader["skipped_count"], 0);
            run.CancelledCount = SqliteCommandHelper.ReadInt(reader["cancelled_count"], 0);
            run.StartedUtc = SqliteCommandHelper.ReadNullableDate(reader["started_utc"]);
            run.CompletedUtc = SqliteCommandHelper.ReadNullableDate(reader["completed_utc"]);
            run.CreatedUtc = SqliteCommandHelper.ReadDate(reader["created_utc"]);
            run.LastUpdateUtc = SqliteCommandHelper.ReadDate(reader["last_update_utc"]);
            run.CommandWindows = SqliteCommandHelper.ReadString(reader["command_windows"]);
            run.OutputParser = SqliteCommandHelper.ReadString(reader["output_parser"]);
            run.ScanSourceActionKey = SqliteCommandHelper.ReadString(reader["scan_source_action_key"]);
            run.ApplicabilityCommand = SqliteCommandHelper.ReadString(reader["applicability_command"]);
            run.ApplicabilityCommandWindows = SqliteCommandHelper.ReadString(reader["applicability_command_windows"]);
            run.MissionMode = SqliteCommandHelper.ReadEnum(reader["mission_mode"], MissionModeEnum.Implementation);
            run.RequiredTools = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<string>>(SqliteCommandHelper.ReadString(reader["required_tools_json"]) ?? "[]") ?? new();
            run.RequiresNetwork = SqliteCommandHelper.ReadBool(reader["requires_network"], false);
            run.InputValues = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, string>>(SqliteCommandHelper.ReadString(reader["input_values_json"]) ?? "{}") ?? new();
            run.FindingsCount = SqliteCommandHelper.ReadInt(reader["findings_count"], 0);
            run.Inputs = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<FleetActionInput>>(SqliteCommandHelper.ReadString(reader["inputs_json"]) ?? "[]") ?? new();
            return run;
        }

        #endregion
    }
}
