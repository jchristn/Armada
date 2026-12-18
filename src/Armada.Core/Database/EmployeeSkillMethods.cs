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

    /// <summary>
    /// The skills attached to employees, the same SQL for both providers.
    /// </summary>
    internal sealed class EmployeeSkillMethods : IEmployeeSkillMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeSkillMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task<List<string>> ReadSkillIdsAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.QueryAsync("SELECT skill_id FROM " + DirectorySchema.EmployeeSkillsTable + " WHERE employee_id = @employee_id ORDER BY created_utc, skill_id;",
                cmd => _Sql.Add(cmd, "@employee_id", employeeId), reader => reader["skill_id"].ToString()!, token);
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, List<string>>> ReadByTenantAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            Dictionary<string, List<string>> result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            await _Sql.QueryAsync("SELECT employee_id, skill_id FROM " + DirectorySchema.EmployeeSkillsTable + " WHERE tenant_id = @tenant_id ORDER BY employee_id, created_utc, skill_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), reader =>
            {
                string employeeId = reader["employee_id"].ToString()!;
                if (!result.TryGetValue(employeeId, out List<string>? ids))
                {
                    ids = new List<string>();
                    result[employeeId] = ids;
                }

                ids.Add(reader["skill_id"].ToString()!);
                return true;
            }, token).ConfigureAwait(false);
            return result;
        }

        /// <inheritdoc />
        public async Task ReplaceAsync(string tenantId, string employeeId, IReadOnlyList<string> skillIds, string? userId, string? byEmployeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            ArgumentNullException.ThrowIfNull(skillIds);
            DateTime now = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + DirectorySchema.EmployeeSkillsTable + " WHERE employee_id = @employee_id;", cmd => _Sql.Add(cmd, "@employee_id", employeeId), token).ConfigureAwait(false);
                int order = 0;
                foreach (string skillId in skillIds.Distinct(StringComparer.Ordinal))
                {
                    DateTime created = now.AddTicks(order++);
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + DirectorySchema.EmployeeSkillsTable + " (employee_id, skill_id, tenant_id, created_by_user_id, created_by_employee_id, created_utc) "
                        + "VALUES (@employee_id, @skill_id, @tenant_id, @user_id, @by_employee_id, @created_utc);", cmd =>
                    {
                        _Sql.Add(cmd, "@employee_id", employeeId);
                        _Sql.Add(cmd, "@skill_id", skillId);
                        _Sql.Add(cmd, "@tenant_id", tenantId);
                        _Sql.Add(cmd, "@user_id", userId);
                        _Sql.Add(cmd, "@by_employee_id", byEmployeeId);
                        _Sql.AddDate(cmd, "@created_utc", created);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> DetachEverywhereAsync(string skillId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(skillId)) throw new ArgumentNullException(nameof(skillId));
            int removed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                removed = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + DirectorySchema.EmployeeSkillsTable + " WHERE skill_id = @skill_id;", cmd => _Sql.Add(cmd, "@skill_id", skillId), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return removed;
        }
    }
}
