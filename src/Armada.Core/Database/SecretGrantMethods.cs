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
    /// Secret grants and their scopes, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class SecretGrantMethods : ISecretGrantMethods
    {
        private const string _Table = SecretGrantsSchema.Table;
        private const string _Scopes = SecretGrantsSchema.ScopesTable;
        private const string _Columns = "id, tenant_id, secret_id, grantee_kind, employee_id, tool_server_id, workflow_profile_id, delivery_mode, variable_name, file_name, harbor_id, key_reach, expires_utc, delegable, granted_by_user_id, granted_by_employee_id, source_grant_id, revoked_utc, revoked_by_user_id, revoked_by_employee_id, last_used_utc, created_utc";
        private const string _Joins = " FROM " + _Table + " g LEFT JOIN " + SecretsSchema.Table + " s ON s.id = g.secret_id LEFT JOIN employees e ON e.id = g.employee_id"
            + " LEFT JOIN " + ToolServersSchema.Table + " t ON t.id = g.tool_server_id LEFT JOIN workflow_profiles w ON w.id = g.workflow_profile_id";
        private const string _Select = "SELECT g.*, s.name AS secret_name, e.name AS employee_name, t.name AS tool_server_name, w.name AS profile_name" + _Joins;
        private readonly BlackBoxSqlDialect _Sql;

        internal SecretGrantMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<SecretGrant> CreateAsync(SecretGrant grant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(grant);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES (@" + _Columns.Replace(", ", ", @", StringComparison.Ordinal) + ");", cmd =>
                    {
                        _Sql.Add(cmd, "@id", grant.Id);
                        _Sql.Add(cmd, "@tenant_id", grant.TenantId);
                        _Sql.Add(cmd, "@secret_id", grant.SecretId);
                        _Sql.Add(cmd, "@grantee_kind", grant.GranteeKind.ToString());
                        _Sql.Add(cmd, "@employee_id", grant.EmployeeId);
                        _Sql.Add(cmd, "@tool_server_id", grant.ToolServerId);
                        _Sql.Add(cmd, "@workflow_profile_id", grant.WorkflowProfileId);
                        _Sql.Add(cmd, "@delivery_mode", grant.DeliveryMode.ToString());
                        _Sql.Add(cmd, "@variable_name", grant.VariableName);
                        _Sql.Add(cmd, "@file_name", grant.FileName);
                        _Sql.Add(cmd, "@harbor_id", grant.HarborId);
                        _Sql.Add(cmd, "@key_reach", grant.KeyReach);
                        _Sql.AddDate(cmd, "@expires_utc", grant.ExpiresUtc);
                        _Sql.Add(cmd, "@delegable", grant.Delegable ? 1 : 0);
                        _Sql.Add(cmd, "@granted_by_user_id", grant.GrantedByUserId);
                        _Sql.Add(cmd, "@granted_by_employee_id", grant.GrantedByEmployeeId);
                        _Sql.Add(cmd, "@source_grant_id", grant.SourceGrantId);
                        _Sql.AddDate(cmd, "@revoked_utc", grant.RevokedUtc);
                        _Sql.Add(cmd, "@revoked_by_user_id", grant.RevokedByUserId);
                        _Sql.Add(cmd, "@revoked_by_employee_id", grant.RevokedByEmployeeId);
                        _Sql.AddDate(cmd, "@last_used_utc", grant.LastUsedUtc);
                        _Sql.AddDate(cmd, "@created_utc", grant.CreatedUtc);
                    }, token).ConfigureAwait(false);
                foreach (SecretGrantScope scope in grant.Scopes)
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Scopes + " (grant_id, kind, value) VALUES (@grant_id, @kind, @value);", cmd =>
                    {
                        _Sql.Add(cmd, "@grant_id", grant.Id);
                        _Sql.Add(cmd, "@kind", scope.Kind.ToString());
                        _Sql.Add(cmd, "@value", scope.Value);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return grant;
        }

        /// <inheritdoc />
        public async Task<SecretGrant?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await ListAsync(" WHERE g.tenant_id = @tenant_id AND g.id = @id", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<SecretGrant>> ListByEmployeeAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return ListAsync(" WHERE g.revoked_utc IS NULL AND g.tenant_id = @tenant_id AND g.employee_id = @employee_id ORDER BY g.created_utc ASC, g.id ASC", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<SecretGrant>> ListByWorkflowProfileAsync(string tenantId, string workflowProfileId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(workflowProfileId)) throw new ArgumentNullException(nameof(workflowProfileId));
            return ListAsync(" WHERE g.revoked_utc IS NULL AND g.tenant_id = @tenant_id AND g.workflow_profile_id = @profile_id ORDER BY g.created_utc ASC, g.id ASC", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@profile_id", workflowProfileId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<SecretGrant>> ListOpenAsync(string? tenantId, CancellationToken token = default)
        {
            return ListAsync(" WHERE g.revoked_utc IS NULL" + (tenantId == null ? "" : " AND g.tenant_id = @tenant_id") + " ORDER BY g.created_utc ASC, g.id ASC", cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<SecretGrant>> EnumerateAsync(SecretGrantQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (query.TenantId != null) conditions.Add("g.tenant_id = @tenant_id");
            if (query.SecretId != null) conditions.Add("g.secret_id = @secret_id");
            if (query.EmployeeId != null) conditions.Add("g.employee_id = @employee_id");
            if (query.WorkflowProfileId != null) conditions.Add("g.workflow_profile_id = @profile_id");
            if (query.GrantedByEmployeeId != null) conditions.Add("g.granted_by_employee_id = @granted_by");
            if (query.IncludeRevoked != true) conditions.Add("g.revoked_utc IS NULL");
            if (query.CreatedAfter.HasValue) conditions.Add("g.created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("g.created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (query.TenantId != null) _Sql.Add(cmd, "@tenant_id", query.TenantId);
                if (query.SecretId != null) _Sql.Add(cmd, "@secret_id", query.SecretId);
                if (query.EmployeeId != null) _Sql.Add(cmd, "@employee_id", query.EmployeeId);
                if (query.WorkflowProfileId != null) _Sql.Add(cmd, "@profile_id", query.WorkflowProfileId);
                if (query.GrantedByEmployeeId != null) _Sql.Add(cmd, "@granted_by", query.GrantedByEmployeeId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " g" + where + ";", bind, token).ConfigureAwait(false);
            List<SecretGrant> page = await ListAsync(where + " ORDER BY g.created_utc " + direction + ", g.id " + direction + _Sql.Page(query.Offset, query.Limit), bind, token).ConfigureAwait(false);
            return EnumerationResult<SecretGrant>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<bool> RevokeAsync(string tenantId, string id, string? userId, string? employeeId, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET revoked_utc = @now, revoked_by_user_id = @user_id, revoked_by_employee_id = @employee_id WHERE tenant_id = @tenant_id AND id = @id AND revoked_utc IS NULL;", cmd =>
                {
                    _Sql.AddDate(cmd, "@now", nowUtc);
                    _Sql.Add(cmd, "@user_id", userId);
                    _Sql.Add(cmd, "@employee_id", employeeId);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public Task TouchAsync(string id, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_used_utc = @now WHERE id = @id;", cmd =>
            {
                _Sql.AddDate(cmd, "@now", nowUtc);
                _Sql.Add(cmd, "@id", id);
            }, token), token);
        }

        private async Task<List<SecretGrant>> ListAsync(string tail, Action<DbCommand> bind, CancellationToken token)
        {
            List<SecretGrant> grants = await _Sql.QueryAsync(_Select + tail + ";", bind, FromReader, token).ConfigureAwait(false);
            foreach (SecretGrant grant in grants)
            {
                grant.Scopes = await _Sql.QueryAsync("SELECT kind, value FROM " + _Scopes + " WHERE grant_id = @grant_id ORDER BY kind ASC, value ASC;", cmd => _Sql.Add(cmd, "@grant_id", grant.Id),
                    reader => new SecretGrantScope(BlackBoxSqlDialect.ReadEnum(reader["kind"], SecretGrantScopeKindEnum.Vessel), BlackBoxSqlDialect.ReadString(reader["value"]) ?? ""), token).ConfigureAwait(false);
            }

            return grants;
        }

        private SecretGrant FromReader(DbDataReader reader)
        {
            SecretGrant grant = new SecretGrant
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                SecretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]) ?? "",
                GranteeKind = BlackBoxSqlDialect.ReadEnum(reader["grantee_kind"], SecretGranteeKindEnum.Employee),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                ToolServerId = BlackBoxSqlDialect.ReadString(reader["tool_server_id"]),
                WorkflowProfileId = BlackBoxSqlDialect.ReadString(reader["workflow_profile_id"]),
                DeliveryMode = BlackBoxSqlDialect.ReadEnum(reader["delivery_mode"], SecretDeliveryModeEnum.Brokered),
                VariableName = BlackBoxSqlDialect.ReadString(reader["variable_name"]),
                FileName = BlackBoxSqlDialect.ReadString(reader["file_name"]),
                HarborId = BlackBoxSqlDialect.ReadString(reader["harbor_id"]),
                KeyReach = BlackBoxSqlDialect.ReadString(reader["key_reach"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                Delegable = BlackBoxSqlDialect.ReadBool(reader["delegable"], false),
                GrantedByUserId = BlackBoxSqlDialect.ReadString(reader["granted_by_user_id"]),
                GrantedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["granted_by_employee_id"]),
                SourceGrantId = BlackBoxSqlDialect.ReadString(reader["source_grant_id"]),
                RevokedUtc = _Sql.ReadDate(reader["revoked_utc"]),
                RevokedByUserId = BlackBoxSqlDialect.ReadString(reader["revoked_by_user_id"]),
                RevokedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["revoked_by_employee_id"]),
                LastUsedUtc = _Sql.ReadDate(reader["last_used_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                SecretName = BlackBoxSqlDialect.ReadString(reader["secret_name"])
            };
            string? employee = BlackBoxSqlDialect.ReadString(reader["employee_name"]);
            string? server = BlackBoxSqlDialect.ReadString(reader["tool_server_name"]);
            grant.GranteeName = grant.GranteeKind == SecretGranteeKindEnum.WorkflowProfile ? BlackBoxSqlDialect.ReadString(reader["profile_name"])
                : grant.GranteeKind == SecretGranteeKindEnum.ToolServer ? (server ?? grant.ToolServerId) + " of " + (employee ?? grant.EmployeeId) : employee;
            return grant;
        }
    }
}
