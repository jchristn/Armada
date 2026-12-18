namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Models;

    /// <summary>
    /// Members of the executives' offices, on both providers. Thread safe.
    /// </summary>
    public sealed class OfficeMemberMethods : IOfficeMemberMethods
    {
        private const string _Office = "tenant_id = @tenant_id AND employee_id = @employee_id";
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        public OfficeMemberMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<OfficeMember?> ReadAsync(string tenantId, string employeeId, string userId, CancellationToken token = default)
        {
            Action<DbCommand> bind = Bind(tenantId, employeeId, userId);
            List<OfficeMember> rows = await _Sql.QueryAsync("SELECT * FROM office_members WHERE " + _Office + " AND user_id = @user_id;", bind, FromReader, token).ConfigureAwait(false);
            return rows.Count == 0 ? null : rows[0];
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<OfficeMember>> EnumerateAsync(string tenantId, string employeeId, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            Action<DbCommand> bind = Bind(tenantId, employeeId);
            query.BindTo(tenantId, employeeId);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM office_members WHERE " + _Office + ";", bind, token).ConfigureAwait(false);
            List<OfficeMember> page = await _Sql.QueryAsync("SELECT * FROM office_members WHERE " + _Office + " ORDER BY created_utc, user_id" + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<OfficeMember>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<string>> EnumerateUserIdsAsync(string tenantId, string employeeId, int maxResults, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT user_id FROM office_members WHERE " + _Office + " ORDER BY created_utc, user_id" + _Sql.Page(0, maxResults) + ";",
                Bind(tenantId, employeeId), reader => reader["user_id"].ToString()!, token);
        }

        /// <inheritdoc />
        public Task SetAsync(OfficeMember member, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(member);
            Action<DbCommand> bind = Bind(member.TenantId, member.EmployeeId, member.UserId);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO office_members (employee_id, user_id, tenant_id, can_approve, added_by_user_id, created_utc) VALUES (@employee_id, @user_id, @tenant_id, @can_approve, @added_by, @created_utc) "
                + "ON CONFLICT (employee_id, user_id) DO UPDATE SET can_approve = excluded.can_approve;", cmd =>
                {
                    bind(cmd);
                    _Sql.Add(cmd, "@can_approve", member.CanApprove ? 1 : 0);
                    _Sql.Add(cmd, "@added_by", member.AddedByUserId);
                    _Sql.AddDate(cmd, "@created_utc", member.CreatedUtc);
                }, token), token);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string employeeId, string userId, CancellationToken token = default)
        {
            Action<DbCommand> bind = Bind(tenantId, employeeId, userId);
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM office_members WHERE " + _Office + " AND user_id = @user_id;", bind, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        private Action<DbCommand> Bind(string tenantId, string employeeId)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
            };
        }

        private Action<DbCommand> Bind(string tenantId, string employeeId, string userId)
        {
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            Action<DbCommand> office = Bind(tenantId, employeeId);
            return cmd =>
            {
                office(cmd);
                _Sql.Add(cmd, "@user_id", userId);
            };
        }

        private OfficeMember FromReader(DbDataReader reader)
        {
            return new OfficeMember
            {
                EmployeeId = reader["employee_id"].ToString()!,
                UserId = reader["user_id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                CanApprove = BlackBoxSqlDialect.ReadBool(reader["can_approve"], false),
                AddedByUserId = BlackBoxSqlDialect.ReadString(reader["added_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
