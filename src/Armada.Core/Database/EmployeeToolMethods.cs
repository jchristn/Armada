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
    using Armada.Core.Models;

    /// <summary>
    /// The names of employees offered as MCP tools, the same SQL for both providers.
    /// </summary>
    internal sealed class EmployeeToolMethods : IEmployeeToolMethods
    {
        private const string _Table = EmployeeToolsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeToolMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<EmployeeTool> UpsertAsync(EmployeeTool tool, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tool);
            tool.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE employee_id = @employee_id;", cmd => _Sql.Add(cmd, "@employee_id", tool.EmployeeId), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (employee_id, tenant_id, tool_name, description, created_by_user_id, created_utc, last_update_utc) "
                    + "VALUES (@employee_id, @tenant_id, @tool_name, @description, @created_by_user_id, @created_utc, @last_update_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", tool.EmployeeId);
                    _Sql.Add(cmd, "@tenant_id", tool.TenantId);
                    _Sql.Add(cmd, "@tool_name", tool.ToolName);
                    _Sql.Add(cmd, "@description", tool.Description);
                    _Sql.Add(cmd, "@created_by_user_id", tool.CreatedByUserId);
                    _Sql.AddDate(cmd, "@created_utc", tool.CreatedUtc);
                    _Sql.AddDate(cmd, "@last_update_utc", tool.LastUpdateUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return tool;
        }

        /// <inheritdoc />
        public async Task<EmployeeTool?> ReadAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE employee_id = @id;", cmd => _Sql.Add(cmd, "@id", employeeId), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EmployeeTool?> ReadByNameAsync(string tenantId, string toolName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(toolName)) throw new ArgumentNullException(nameof(toolName));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND tool_name = @name;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", toolName);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE employee_id = @id;", cmd => _Sql.Add(cmd, "@id", employeeId), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public Task<List<EmployeeTool>> EnumerateAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id ORDER BY tool_name;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        private EmployeeTool FromReader(DbDataReader reader)
        {
            return new EmployeeTool
            {
                EmployeeId = reader["employee_id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                ToolName = reader["tool_name"].ToString()!,
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
