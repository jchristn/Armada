namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Releases that a workflow publishes, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class ReleaseWorkflowMethods : IReleaseWorkflowMethods
    {
        private const string _Table = ReleaseWorkflowsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal ReleaseWorkflowMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> TryClaimAsync(ReleaseWorkflow workflow, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(workflow);
            bool claimed = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                claimed = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (release_id, tenant_id, vessel_id, publisher, workflow, version, commit_hash, tag_name, approval_id, state, run_id, run_url, message, employee_id, lineage_id, created_utc, last_update_utc, completed_utc) VALUES (@release_id, @tenant_id, @vessel_id, @publisher, @workflow, @version, @commit_hash, @tag_name, @approval_id, @state, @run_id, @run_url, @message, @employee_id, @lineage_id, @created_utc, @last_update_utc, @completed_utc) ON CONFLICT DO NOTHING;", cmd => Bind(cmd, workflow), token).ConfigureAwait(false) > 0;
            }, token).ConfigureAwait(false);
            return claimed;
        }

        /// <inheritdoc />
        public Task UpdateAsync(ReleaseWorkflow workflow, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(workflow);
            workflow.LastUpdateUtc = DateTime.UtcNow;
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET vessel_id = @vessel_id, publisher = @publisher, workflow = @workflow, version = @version, commit_hash = @commit_hash, tag_name = @tag_name, approval_id = @approval_id, state = @state, run_id = @run_id, run_url = @run_url, message = @message, employee_id = @employee_id, lineage_id = @lineage_id, last_update_utc = @last_update_utc, completed_utc = @completed_utc WHERE release_id = @release_id;", cmd => Bind(cmd, workflow), token), token);
        }

        /// <inheritdoc />
        public async Task<ReleaseWorkflow?> ReadAsync(string tenantId, string releaseId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(releaseId)) throw new ArgumentNullException(nameof(releaseId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND release_id = @release_id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@release_id", releaseId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<ReleaseWorkflow>> ListUnfinishedAsync(int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE state IN ('Claimed', 'Started', 'Running') ORDER BY created_utc, release_id" + _Sql.Page(0, limit) + ";", null, FromReader, token);
        }

        private void Bind(DbCommand cmd, ReleaseWorkflow workflow)
        {
            _Sql.Add(cmd, "@release_id", workflow.ReleaseId);
            _Sql.Add(cmd, "@tenant_id", workflow.TenantId);
            _Sql.Add(cmd, "@vessel_id", workflow.VesselId);
            _Sql.Add(cmd, "@publisher", workflow.Publisher.ToString());
            _Sql.Add(cmd, "@workflow", workflow.Workflow);
            _Sql.Add(cmd, "@version", workflow.Version);
            _Sql.Add(cmd, "@commit_hash", workflow.Commit);
            _Sql.Add(cmd, "@tag_name", workflow.TagName);
            _Sql.Add(cmd, "@approval_id", workflow.ApprovalId);
            _Sql.Add(cmd, "@state", workflow.State.ToString());
            _Sql.Add(cmd, "@run_id", workflow.RunId);
            _Sql.Add(cmd, "@run_url", workflow.RunUrl);
            _Sql.Add(cmd, "@message", workflow.Message);
            _Sql.Add(cmd, "@employee_id", workflow.EmployeeId);
            _Sql.Add(cmd, "@lineage_id", workflow.LineageId);
            _Sql.AddDate(cmd, "@created_utc", workflow.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", workflow.LastUpdateUtc);
            _Sql.AddDate(cmd, "@completed_utc", workflow.CompletedUtc);
        }

        private ReleaseWorkflow FromReader(DbDataReader reader)
        {
            return new ReleaseWorkflow
            {
                ReleaseId = BlackBoxSqlDialect.ReadString(reader["release_id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                Publisher = BlackBoxSqlDialect.ReadEnum(reader["publisher"], ReleasePublisherEnum.WorkflowDispatch),
                Workflow = BlackBoxSqlDialect.ReadString(reader["workflow"]),
                Version = BlackBoxSqlDialect.ReadString(reader["version"]) ?? "",
                Commit = BlackBoxSqlDialect.ReadString(reader["commit_hash"]) ?? "",
                TagName = BlackBoxSqlDialect.ReadString(reader["tag_name"]) ?? "",
                ApprovalId = BlackBoxSqlDialect.ReadString(reader["approval_id"]) ?? "",
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ReleaseWorkflowStateEnum.Claimed),
                RunId = reader["run_id"] is DBNull ? null : Convert.ToInt64(reader["run_id"]),
                RunUrl = BlackBoxSqlDialect.ReadString(reader["run_url"]),
                Message = BlackBoxSqlDialect.ReadString(reader["message"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"])
            };
        }
    }
}
