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
    /// Scratch workspaces, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class ScratchWorkspaceMethods : IScratchWorkspaceMethods
    {
        private const string _Table = WorkspaceKindsSchema.Table;
        private const string _Columns = "id, tenant_id, user_id, kind, status, employee_id, mission_id, voyage_id, lineage_id, harbor_id, path, template, seed_artifact_ids_json, "
            + "max_bytes, bytes_used, measured_utc, retention_days, expires_utc, cleaned_utc, note, created_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal ScratchWorkspaceMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ScratchWorkspace> CreateAsync(ScratchWorkspace workspace, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            string values = "@" + String.Join(", @", _Columns.Split(", "));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES (" + values + ");",
                cmd => Bind(cmd, workspace), token), token).ConfigureAwait(false);
            return workspace;
        }

        /// <inheritdoc />
        public async Task<ScratchWorkspace> UpdateAsync(ScratchWorkspace workspace, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            workspace.LastUpdateUtc = DateTime.UtcNow;
            string set = String.Join(", ", _Columns.Split(", ").Where(c => c != "id" && c != "tenant_id" && c != "created_utc").Select(c => c + " = @" + c));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET " + set + " WHERE id = @id;",
                cmd => Bind(cmd, workspace), token), token).ConfigureAwait(false);
            return workspace;
        }

        /// <inheritdoc />
        public async Task<ScratchWorkspace?> ReadAsync(string? tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            string where = tenantId == null ? "id = @id" : "id = @id AND tenant_id = @tenant_id";
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE " + where + ";", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ScratchWorkspace?> ReadByMissionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE mission_id = @mission_id ORDER BY created_utc DESC;",
                cmd => _Sql.Add(cmd, "@mission_id", missionId), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ScratchWorkspace?> ReadPersistentAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE tenant_id = @tenant_id AND employee_id = @employee_id AND kind = @kind AND status <> @cleaned ORDER BY created_utc;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.Add(cmd, "@kind", ScratchWorkspaceKindEnum.Persistent.ToString());
                _Sql.Add(cmd, "@cleaned", ScratchWorkspaceStatusEnum.Cleaned.ToString());
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<ScratchWorkspace>> EnumerateOpenByLineageAsync(string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE lineage_id = @lineage_id AND status <> @cleaned ORDER BY created_utc;", cmd =>
            {
                _Sql.Add(cmd, "@lineage_id", lineageId);
                _Sql.Add(cmd, "@cleaned", ScratchWorkspaceStatusEnum.Cleaned.ToString());
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<ScratchWorkspace>> EnumerateOpenAsync(int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE status <> @cleaned ORDER BY created_utc, id" + _Sql.Page(0, Math.Max(1, limit)) + ";",
                cmd => _Sql.Add(cmd, "@cleaned", ScratchWorkspaceStatusEnum.Cleaned.ToString()), FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<ScratchWorkspace>> EnumerateExpiredAsync(DateTime utcNow, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE status <> @cleaned AND expires_utc IS NOT NULL AND expires_utc <= @now ORDER BY expires_utc, id"
                + _Sql.Page(0, Math.Max(1, limit)) + ";", cmd =>
                {
                    _Sql.Add(cmd, "@cleaned", ScratchWorkspaceStatusEnum.Cleaned.ToString());
                    _Sql.AddDate(cmd, "@now", utcNow);
                }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<long> SumBytesAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.ScalarLongAsync("SELECT COALESCE(SUM(bytes_used), 0) FROM " + _Table + " WHERE tenant_id = @tenant_id AND status <> @cleaned;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@cleaned", ScratchWorkspaceStatusEnum.Cleaned.ToString());
            }, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ScratchWorkspace>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (!String.IsNullOrEmpty(query.Status)) conditions.Add("status = @status");
            if (!String.IsNullOrEmpty(query.MissionId)) conditions.Add("mission_id = @mission_id");
            if (!String.IsNullOrEmpty(query.VoyageId)) conditions.Add("voyage_id = @voyage_id");
            if (!String.IsNullOrEmpty(query.Employee)) conditions.Add("employee_id = @employee_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (!String.IsNullOrEmpty(query.Status)) _Sql.Add(cmd, "@status", query.Status);
                if (!String.IsNullOrEmpty(query.MissionId)) _Sql.Add(cmd, "@mission_id", query.MissionId);
                if (!String.IsNullOrEmpty(query.VoyageId)) _Sql.Add(cmd, "@voyage_id", query.VoyageId);
                if (!String.IsNullOrEmpty(query.Employee)) _Sql.Add(cmd, "@employee_id", query.Employee);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<ScratchWorkspace> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction
                + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<ScratchWorkspace>.Create(query, page, total);
        }

        private void Bind(DbCommand cmd, ScratchWorkspace workspace)
        {
            _Sql.Add(cmd, "@id", workspace.Id);
            _Sql.Add(cmd, "@tenant_id", workspace.TenantId);
            _Sql.Add(cmd, "@user_id", workspace.UserId);
            _Sql.Add(cmd, "@kind", workspace.Kind.ToString());
            _Sql.Add(cmd, "@status", workspace.Status.ToString());
            _Sql.Add(cmd, "@employee_id", workspace.EmployeeId);
            _Sql.Add(cmd, "@mission_id", workspace.MissionId);
            _Sql.Add(cmd, "@voyage_id", workspace.VoyageId);
            _Sql.Add(cmd, "@lineage_id", workspace.LineageId);
            _Sql.Add(cmd, "@harbor_id", workspace.HarborId);
            _Sql.Add(cmd, "@path", workspace.Path);
            _Sql.Add(cmd, "@template", workspace.Template);
            _Sql.Add(cmd, "@seed_artifact_ids_json", workspace.SeedArtifactIdsJson);
            _Sql.Add(cmd, "@max_bytes", workspace.MaxBytes);
            _Sql.Add(cmd, "@bytes_used", workspace.BytesUsed);
            _Sql.AddDate(cmd, "@measured_utc", workspace.MeasuredUtc);
            _Sql.Add(cmd, "@retention_days", workspace.RetentionDays);
            _Sql.AddDate(cmd, "@expires_utc", workspace.ExpiresUtc);
            _Sql.AddDate(cmd, "@cleaned_utc", workspace.CleanedUtc);
            _Sql.Add(cmd, "@note", workspace.Note);
            _Sql.AddDate(cmd, "@created_utc", workspace.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", workspace.LastUpdateUtc);
        }

        private ScratchWorkspace FromReader(DbDataReader reader)
        {
            return new ScratchWorkspace
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], ScratchWorkspaceKindEnum.Mission),
                Status = BlackBoxSqlDialect.ReadEnum(reader["status"], ScratchWorkspaceStatusEnum.Pending),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                HarborId = BlackBoxSqlDialect.ReadString(reader["harbor_id"]),
                Path = BlackBoxSqlDialect.ReadString(reader["path"]),
                Template = BlackBoxSqlDialect.ReadString(reader["template"]),
                SeedArtifactIdsJson = BlackBoxSqlDialect.ReadString(reader["seed_artifact_ids_json"]),
                MaxBytes = BlackBoxSqlDialect.ReadLong(reader["max_bytes"], 0),
                BytesUsed = BlackBoxSqlDialect.ReadLong(reader["bytes_used"], 0),
                MeasuredUtc = _Sql.ReadDate(reader["measured_utc"]),
                RetentionDays = (int)BlackBoxSqlDialect.ReadLong(reader["retention_days"], 7),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                CleanedUtc = _Sql.ReadDate(reader["cleaned_utc"]),
                Note = BlackBoxSqlDialect.ReadString(reader["note"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
