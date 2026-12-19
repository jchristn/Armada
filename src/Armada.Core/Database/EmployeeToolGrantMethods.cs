namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The tool servers employees hold, the same SQL for both providers. Reads join the server's name and effect class.
    /// Thread safe.
    /// </summary>
    internal sealed class EmployeeToolGrantMethods : IEmployeeToolGrantMethods
    {
        private const string _Table = EmployeeToolGrantsSchema.Table;
        private const string _Select = "SELECT g.*, s.name AS tool_server_name, s.effect_class AS effect_class FROM " + _Table + " g LEFT JOIN "
            + ToolServersSchema.Table + " s ON s.id = g.tool_server_id";
        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeToolGrantMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> GrantAsync(EmployeeToolGrant grant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(grant);
            bool created = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                long existing = await _Sql.ScalarLongAsync(conn, tx, "SELECT COUNT(*) FROM " + _Table + " WHERE employee_id = @employee_id AND tool_server_id = @tool_server_id;", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", grant.EmployeeId);
                    _Sql.Add(cmd, "@tool_server_id", grant.ToolServerId);
                }, token).ConfigureAwait(false);
                if (existing > 0) return;
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (employee_id, tool_server_id, tenant_id, granted_by_user_id, created_utc) VALUES (@employee_id, @tool_server_id, @tenant_id, @granted_by_user_id, @created_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", grant.EmployeeId);
                    _Sql.Add(cmd, "@tool_server_id", grant.ToolServerId);
                    _Sql.Add(cmd, "@tenant_id", grant.TenantId);
                    _Sql.Add(cmd, "@granted_by_user_id", grant.GrantedByUserId);
                    _Sql.AddDate(cmd, "@created_utc", grant.CreatedUtc);
                }, token).ConfigureAwait(false);
                created = true;
            }, token).ConfigureAwait(false);
            return created;
        }

        /// <inheritdoc />
        public async Task<bool> RevokeAsync(string tenantId, string employeeId, string toolServerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (String.IsNullOrEmpty(toolServerId)) throw new ArgumentNullException(nameof(toolServerId));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE tenant_id = @tenant_id AND employee_id = @employee_id AND tool_server_id = @tool_server_id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@employee_id", employeeId);
                    _Sql.Add(cmd, "@tool_server_id", toolServerId);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public Task<List<EmployeeToolGrant>> ListByEmployeeAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.QueryAsync(_Select + " WHERE g.tenant_id = @tenant_id AND g.employee_id = @employee_id ORDER BY g.created_utc ASC, g.tool_server_id ASC;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<EmployeeToolGrant>> ListByServerAsync(string tenantId, string toolServerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(toolServerId)) throw new ArgumentNullException(nameof(toolServerId));
            return _Sql.QueryAsync(_Select + " WHERE g.tenant_id = @tenant_id AND g.tool_server_id = @tool_server_id ORDER BY g.created_utc ASC, g.employee_id ASC;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@tool_server_id", toolServerId);
            }, FromReader, token);
        }

        private EmployeeToolGrant FromReader(DbDataReader reader)
        {
            return new EmployeeToolGrant
            {
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]) ?? "",
                ToolServerId = BlackBoxSqlDialect.ReadString(reader["tool_server_id"]) ?? "",
                ToolServerName = BlackBoxSqlDialect.ReadString(reader["tool_server_name"]),
                EffectClass = BlackBoxSqlDialect.ReadNullableEnum<ToolServerEffectClassEnum>(reader["effect_class"]),
                GrantedByUserId = BlackBoxSqlDialect.ReadString(reader["granted_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
