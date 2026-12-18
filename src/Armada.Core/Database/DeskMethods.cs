namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Models;

    /// <summary>
    /// Stored desks, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class DeskMethods : IDeskMethods
    {
        private const string _Table = ReportsSchema.DesksTable;
        private readonly BlackBoxSqlDialect _Sql;

        internal DeskMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<StoredDesk?> ReadAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) return null;
            return (await _Sql.QueryAsync("SELECT content_json, stale FROM " + _Table + " WHERE employee_id = @id;", cmd => _Sql.Add(cmd, "@id", employeeId), reader =>
            {
                Desk? desk = null;
                try
                {
                    desk = JsonSerializer.Deserialize<Desk>(BlackBoxSqlDialect.ReadString(reader["content_json"]) ?? "{}");
                }
                catch (JsonException)
                {
                    desk = null;
                }

                return desk == null ? null : new StoredDesk { Desk = desk, Stale = BlackBoxSqlDialect.ReadBool(reader["stale"], true) };
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task UpsertAsync(Desk desk, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(desk);
            string content = JsonSerializer.Serialize(desk);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (employee_id, tenant_id, content_json, stale, built_utc) VALUES (@id, @tenant, @content, 0, @built)"
                + " ON CONFLICT (employee_id) DO UPDATE SET tenant_id = @tenant, content_json = @content, stale = 0, built_utc = @built;", cmd =>
                {
                    _Sql.Add(cmd, "@id", desk.EmployeeId);
                    _Sql.Add(cmd, "@tenant", desk.TenantId);
                    _Sql.Add(cmd, "@content", content);
                    _Sql.AddDate(cmd, "@built", desk.BuiltUtc);
                }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> MarkStaleAsync(string? tenantId, CancellationToken token = default)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET stale = 1 WHERE stale = 0" + (tenantId == null ? "" : " AND tenant_id = @tenant") + ";", cmd =>
                {
                    if (tenantId != null) _Sql.Add(cmd, "@tenant", tenantId);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) return;
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE employee_id = @id;", cmd => _Sql.Add(cmd, "@id", employeeId), token), token).ConfigureAwait(false);
        }
    }
}
