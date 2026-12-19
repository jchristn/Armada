namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// PostgreSQL implementation of fleet action run target persistence.
    /// </summary>
    public class FleetActionRunTargetMethods : IFleetActionRunTargetMethods
    {
        #region Private-Members

        private readonly string _ConnectionString;
        private readonly SemaphoreSlim? _WriteLock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public FleetActionRunTargetMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            _ConnectionString = driver.ConnectionString;
            _WriteLock = null;
        }
        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<FleetActionRunTarget> CreateAsync(FleetActionRunTarget target, CancellationToken token = default)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (String.IsNullOrEmpty(target.Id)) target.Id = Constants.IdGenerator.GenerateKSortable(Constants.FleetActionRunTargetIdPrefix, 24);
            target.LastUpdateUtc = DateTime.UtcNow;

            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, @"INSERT INTO fleet_action_run_targets
                    (id, tenant_id, run_id, vessel_id, vessel_name, status, skip_reason, failure_reason, rendered_text, exit_code, output_text, error_text, output_truncated, voyage_id, started_utc, completed_utc, duration_ms, created_utc, last_update_utc, scan_summary, lineage_id)
                    VALUES
                    (@id, @tenant_id, @run_id, @vessel_id, @vessel_name, @status, @skip_reason, @failure_reason, @rendered_text, @exit_code, @output_text, @error_text, @output_truncated, @voyage_id, @started_utc, @completed_utc, @duration_ms, @created_utc, @last_update_utc, @scan_summary, @lineage_id);",
                    cmd => Bind(cmd, target), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);

            return target;
        }

        /// <inheritdoc />
        public async Task<FleetActionRunTarget?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<FleetActionRunTarget> results = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM fleet_action_run_targets WHERE id = @id;",
                cmd => PostgresqlCommandHelper.Add(cmd, "@id", id),
                FromReader, token).ConfigureAwait(false);
            return results.Count > 0 ? results[0] : null;
        }

        /// <inheritdoc />
        public async Task<FleetActionRunTarget?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<FleetActionRunTarget> results = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM fleet_action_run_targets WHERE tenant_id = @tenant_id AND id = @id;",
                cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    PostgresqlCommandHelper.Add(cmd, "@id", id);
                },
                FromReader, token).ConfigureAwait(false);
            return results.Count > 0 ? results[0] : null;
        }

        /// <inheritdoc />
        public async Task<FleetActionRunTarget?> FindByLineageAsync(string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            List<FleetActionRunTarget> results = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM fleet_action_run_targets WHERE lineage_id = @lineage_id ORDER BY created_utc DESC;",
                cmd => PostgresqlCommandHelper.Add(cmd, "@lineage_id", lineageId),
                FromReader, token).ConfigureAwait(false);
            return results.Count > 0 ? results[0] : null;
        }

        /// <inheritdoc />
        public async Task<FleetActionRunTarget> UpdateAsync(FleetActionRunTarget target, CancellationToken token = default)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (String.IsNullOrEmpty(target.Id)) throw new ArgumentException("Target identifier is required.", nameof(target));
            target.LastUpdateUtc = DateTime.UtcNow;

            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, @"UPDATE fleet_action_run_targets SET
                    tenant_id = @tenant_id, run_id = @run_id, vessel_id = @vessel_id, vessel_name = @vessel_name,
                    status = @status, skip_reason = @skip_reason, failure_reason = @failure_reason,
                    rendered_text = @rendered_text, exit_code = @exit_code, output_text = @output_text,
                    error_text = @error_text, output_truncated = @output_truncated, voyage_id = @voyage_id,
                    started_utc = @started_utc, completed_utc = @completed_utc, duration_ms = @duration_ms,
                    created_utc = @created_utc, scan_summary = @scan_summary, last_update_utc = @last_update_utc
                    WHERE id = @id;", cmd => Bind(cmd, target), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);

            return target;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<FleetActionRunTarget>> EnumerateByRunAsync(string tenantId, string runId, FleetActionTargetStatusEnum? status, PagedQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));

            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(tenantId, runId, status);

            string where = " WHERE tenant_id = @tenant_id AND run_id = @run_id" + (status.HasValue ? " AND status = @status" : String.Empty);
            Action<NpgsqlCommand> bind = cmd =>
            {
                PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                PostgresqlCommandHelper.Add(cmd, "@run_id", runId);
                if (status.HasValue) PostgresqlCommandHelper.Add(cmd, "@status", status.Value.ToString());
            };

            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await PostgresqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM fleet_action_run_targets" + where + ";", bind, token).ConfigureAwait(false);
                List<FleetActionRunTarget> rows = await PostgresqlCommandHelper.QueryAsync(conn,
                    "SELECT * FROM fleet_action_run_targets" + where + " ORDER BY vessel_name ASC, id ASC" + PostgresqlCommandHelper.Page(query.Offset, query.Limit) + ";",
                    bind, FromReader, token).ConfigureAwait(false);
                return EnumerationResult<FleetActionRunTarget>.Create(query, rows, total);
            }
        }

        /// <inheritdoc />
        public async Task<List<FleetActionRunTarget>> ReadAllByRunAsync(string runId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));
            return await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM fleet_action_run_targets WHERE run_id = @run_id ORDER BY vessel_name ASC, id ASC;",
                cmd => PostgresqlCommandHelper.Add(cmd, "@run_id", runId),
                FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteByRunAsync(string runId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM fleet_action_run_targets WHERE run_id = @run_id;", cmd => PostgresqlCommandHelper.Add(cmd, "@run_id", runId), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static void Bind(NpgsqlCommand cmd, FleetActionRunTarget target)
        {
            PostgresqlCommandHelper.Add(cmd, "@id", target.Id);
            PostgresqlCommandHelper.Add(cmd, "@tenant_id", target.TenantId);
            PostgresqlCommandHelper.Add(cmd, "@run_id", target.RunId);
            PostgresqlCommandHelper.Add(cmd, "@vessel_id", target.VesselId);
            PostgresqlCommandHelper.Add(cmd, "@vessel_name", target.VesselName);
            PostgresqlCommandHelper.Add(cmd, "@status", target.Status.ToString());
            PostgresqlCommandHelper.Add(cmd, "@skip_reason", target.SkipReason);
            PostgresqlCommandHelper.Add(cmd, "@failure_reason", target.FailureReason);
            PostgresqlCommandHelper.Add(cmd, "@rendered_text", target.RenderedText);
            PostgresqlCommandHelper.Add(cmd, "@exit_code", target.ExitCode);
            PostgresqlCommandHelper.Add(cmd, "@output_text", target.OutputText);
            PostgresqlCommandHelper.Add(cmd, "@error_text", target.ErrorText);
            PostgresqlCommandHelper.Add(cmd, "@output_truncated", target.OutputTruncated);
            PostgresqlCommandHelper.Add(cmd, "@voyage_id", target.VoyageId);
            PostgresqlCommandHelper.AddDate(cmd, "@started_utc", target.StartedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@completed_utc", target.CompletedUtc);
            PostgresqlCommandHelper.Add(cmd, "@duration_ms", target.DurationMs);
            PostgresqlCommandHelper.AddDate(cmd, "@created_utc", target.CreatedUtc);
            PostgresqlCommandHelper.Add(cmd, "@scan_summary", target.ScanSummary);
            PostgresqlCommandHelper.Add(cmd, "@lineage_id", target.LineageId);
            PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", target.LastUpdateUtc);
        }

        private static FleetActionRunTarget FromReader(NpgsqlDataReader reader)
        {
            FleetActionRunTarget target = new FleetActionRunTarget();
            target.Id = reader["id"].ToString()!;
            target.TenantId = PostgresqlCommandHelper.ReadString(reader["tenant_id"]);
            target.RunId = PostgresqlCommandHelper.ReadString(reader["run_id"]);
            target.VesselId = PostgresqlCommandHelper.ReadString(reader["vessel_id"]) ?? String.Empty;
            target.VesselName = PostgresqlCommandHelper.ReadString(reader["vessel_name"]) ?? String.Empty;
            target.Status = PostgresqlCommandHelper.ReadEnum(reader["status"], FleetActionTargetStatusEnum.Pending);
            target.SkipReason = PostgresqlCommandHelper.ReadString(reader["skip_reason"]);
            target.FailureReason = PostgresqlCommandHelper.ReadString(reader["failure_reason"]);
            target.RenderedText = PostgresqlCommandHelper.ReadString(reader["rendered_text"]);
            target.ExitCode = PostgresqlCommandHelper.ReadNullableInt(reader["exit_code"]);
            target.OutputText = PostgresqlCommandHelper.ReadString(reader["output_text"]);
            target.ErrorText = PostgresqlCommandHelper.ReadString(reader["error_text"]);
            target.OutputTruncated = PostgresqlCommandHelper.ReadBool(reader["output_truncated"], false);
            target.VoyageId = PostgresqlCommandHelper.ReadString(reader["voyage_id"]);
            target.StartedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["started_utc"]);
            target.CompletedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["completed_utc"]);
            target.DurationMs = PostgresqlCommandHelper.ReadNullableLong(reader["duration_ms"]);
            target.CreatedUtc = PostgresqlCommandHelper.ReadDate(reader["created_utc"]);
            target.LastUpdateUtc = PostgresqlCommandHelper.ReadDate(reader["last_update_utc"]);
            target.ScanSummary = PostgresqlCommandHelper.ReadString(reader["scan_summary"]);
            target.LineageId = PostgresqlCommandHelper.ReadString(reader["lineage_id"]);
            return target;
        }

        #endregion
    }
}
