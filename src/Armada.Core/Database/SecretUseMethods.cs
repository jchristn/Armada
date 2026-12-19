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
    /// The deliveries of secrets to runs, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class SecretUseMethods : ISecretUseMethods
    {
        private const string _Table = SecretUsesSchema.Table;
        private const string _Columns = "id, tenant_id, grant_id, secret_id, secret_name, run_kind, run_id, mission_id, vessel_id, registry_id, harbor_id, delivery_mode, variable_name, tool_server_id, ended_utc, created_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal SecretUseMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<SecretUse> CreateAsync(SecretUse use, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(use);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + AttributionColumns.Names(AttributionColumns.All)
                + ") VALUES (@" + _Columns.Replace(", ", ", @", StringComparison.Ordinal) + AttributionColumns.Values(AttributionColumns.All) + ");", cmd =>
                    {
                        _Sql.Add(cmd, "@id", use.Id);
                        _Sql.Add(cmd, "@tenant_id", use.TenantId);
                        _Sql.Add(cmd, "@grant_id", use.GrantId);
                        _Sql.Add(cmd, "@secret_id", use.SecretId);
                        _Sql.Add(cmd, "@secret_name", use.SecretName);
                        _Sql.Add(cmd, "@run_kind", use.RunKind.ToString());
                        _Sql.Add(cmd, "@run_id", use.RunId);
                        _Sql.Add(cmd, "@mission_id", use.MissionId);
                        _Sql.Add(cmd, "@vessel_id", use.VesselId);
                        _Sql.Add(cmd, "@registry_id", use.RegistryId);
                        _Sql.Add(cmd, "@harbor_id", use.HarborId);
                        _Sql.Add(cmd, "@delivery_mode", use.DeliveryMode.ToString());
                        _Sql.Add(cmd, "@variable_name", use.VariableName);
                        _Sql.Add(cmd, "@tool_server_id", use.ToolServerId);
                        _Sql.AddDate(cmd, "@ended_utc", use.EndedUtc);
                        _Sql.AddDate(cmd, "@created_utc", use.CreatedUtc);
                        AttributionColumns.Bind(cmd, AttributionColumns.All, use, use.MissionId, null);
                    }, token), token).ConfigureAwait(false);
            return use;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<SecretUse>> EnumerateAsync(SecretUseQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (query.TenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.SecretId != null) conditions.Add("secret_id = @secret_id");
            if (query.GrantId != null) conditions.Add("grant_id = @grant_id");
            if (query.EmployeeId != null) conditions.Add("employee_id = @employee_id");
            if (query.RunId != null) conditions.Add("run_id = @run_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (query.TenantId != null) _Sql.Add(cmd, "@tenant_id", query.TenantId);
                if (query.SecretId != null) _Sql.Add(cmd, "@secret_id", query.SecretId);
                if (query.GrantId != null) _Sql.Add(cmd, "@grant_id", query.GrantId);
                if (query.EmployeeId != null) _Sql.Add(cmd, "@employee_id", query.EmployeeId);
                if (query.RunId != null) _Sql.Add(cmd, "@run_id", query.RunId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<SecretUse> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<SecretUse>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<SecretUse>> ListRecentAsync(DateTime sinceUtc, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE created_utc >= @since OR ended_utc IS NULL OR ended_utc >= @since ORDER BY created_utc DESC, id DESC LIMIT 1000;", cmd => _Sql.AddDate(cmd, "@since", sinceUtc), FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<SecretUse>> ListOfWorkAsync(string tenantId, string? vesselId, IReadOnlyCollection<string> missionIds, IReadOnlyCollection<string> lineageIds, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            ArgumentNullException.ThrowIfNull(missionIds);
            ArgumentNullException.ThrowIfNull(lineageIds);
            List<string> any = new List<string>();
            if (vesselId != null) any.Add("vessel_id = @vessel_id");
            if (missionIds.Count > 0) any.Add("mission_id IN (" + String.Join(", ", Enumerable.Range(0, missionIds.Count).Select(i => "@mission" + i)) + ")");
            if (lineageIds.Count > 0) any.Add("lineage_id IN (" + String.Join(", ", Enumerable.Range(0, lineageIds.Count).Select(i => "@lineage" + i)) + ")");
            if (any.Count == 0) return Task.FromResult(new List<SecretUse>());
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id IN (SELECT MAX(id) FROM " + _Table + " WHERE tenant_id = @tenant_id AND (" + String.Join(" OR ", any) + ") GROUP BY secret_id) ORDER BY secret_id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                if (vesselId != null) _Sql.Add(cmd, "@vessel_id", vesselId);
                int index = 0;
                foreach (string mission in missionIds) _Sql.Add(cmd, "@mission" + index++, mission);
                index = 0;
                foreach (string lineage in lineageIds) _Sql.Add(cmd, "@lineage" + index++, lineage);
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task EndAsync(string runId, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET ended_utc = @now WHERE run_id = @run_id AND ended_utc IS NULL;", cmd =>
            {
                _Sql.AddDate(cmd, "@now", nowUtc);
                _Sql.Add(cmd, "@run_id", runId);
            }, token), token);
        }

        private SecretUse FromReader(DbDataReader reader)
        {
            SecretUse use = new SecretUse
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                GrantId = BlackBoxSqlDialect.ReadString(reader["grant_id"]) ?? "",
                SecretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]) ?? "",
                SecretName = BlackBoxSqlDialect.ReadString(reader["secret_name"]) ?? "",
                RunKind = BlackBoxSqlDialect.ReadEnum(reader["run_kind"], SecretRunKindEnum.Mission),
                RunId = BlackBoxSqlDialect.ReadString(reader["run_id"]) ?? "",
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                RegistryId = BlackBoxSqlDialect.ReadString(reader["registry_id"]),
                HarborId = BlackBoxSqlDialect.ReadString(reader["harbor_id"]),
                DeliveryMode = BlackBoxSqlDialect.ReadEnum(reader["delivery_mode"], SecretDeliveryModeEnum.Brokered),
                VariableName = BlackBoxSqlDialect.ReadString(reader["variable_name"]),
                ToolServerId = BlackBoxSqlDialect.ReadString(reader["tool_server_id"]),
                EndedUtc = _Sql.ReadDate(reader["ended_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
            AttributionColumns.Read(reader, AttributionColumns.All, use);
            return use;
        }
    }
}
