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
    /// Team connections, the same SQL for both providers.
    /// </summary>
    internal sealed class TeamConnectionMethods : ITeamConnectionMethods
    {
        private const string _Table = TeamConnectionsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal TeamConnectionMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<TeamConnection> CreateAsync(TeamConnection connection, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            if (String.CompareOrdinal(connection.FirstEmployeeId, connection.SecondEmployeeId) > 0)
            {
                string first = connection.FirstEmployeeId;
                connection.FirstEmployeeId = connection.SecondEmployeeId;
                connection.SecondEmployeeId = first;
            }

            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, first_employee_id, second_employee_id, reason, created_by_user_id, created_by_employee_id, created_utc, last_update_utc) "
                + "VALUES (@id, @tenant_id, @first, @second, @reason, @user_id, @employee_id, @created_utc, @last_update_utc);", cmd =>
            {
                _Sql.Add(cmd, "@id", connection.Id);
                _Sql.Add(cmd, "@tenant_id", connection.TenantId);
                _Sql.Add(cmd, "@first", connection.FirstEmployeeId);
                _Sql.Add(cmd, "@second", connection.SecondEmployeeId);
                _Sql.Add(cmd, "@reason", connection.Reason);
                _Sql.Add(cmd, "@user_id", connection.CreatedByUserId);
                _Sql.Add(cmd, "@employee_id", connection.CreatedByEmployeeId);
                _Sql.AddDate(cmd, "@created_utc", connection.CreatedUtc);
                _Sql.AddDate(cmd, "@last_update_utc", connection.LastUpdateUtc);
            }, token), token).ConfigureAwait(false);
            return connection;
        }

        /// <inheritdoc />
        public async Task<TeamConnection?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<TeamConnection?> ReadPairAsync(string tenantId, string firstEmployeeId, string secondEmployeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            bool swap = String.CompareOrdinal(firstEmployeeId, secondEmployeeId) > 0;
            string first = swap ? secondEmployeeId : firstEmployeeId;
            string second = swap ? firstEmployeeId : secondEmployeeId;
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND first_employee_id = @first AND second_employee_id = @second;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@first", first);
                _Sql.Add(cmd, "@second", second);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public Task<List<TeamConnection>> EnumerateAllAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id ORDER BY created_utc, id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<TeamConnection>> EnumeratePageAsync(EnumerationQuery query, string tenantId, IReadOnlyList<string>? touching = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            query.BindTo(tenantId, touching == null ? null : String.Join(",", touching));
            List<string> conditions = new List<string> { "tenant_id = @tenant_id" };
            List<QueryParameter> parameters = new List<QueryParameter> { new QueryParameter("@tenant_id", tenantId) };
            if (touching != null)
            {
                if (touching.Count == 0) return EnumerationResult<TeamConnection>.Create(query, new List<TeamConnection>(), 0);
                List<string> names = new List<string>();
                for (int i = 0; i < touching.Count; i++)
                {
                    names.Add("@touch" + i);
                    parameters.Add(new QueryParameter("@touch" + i, touching[i]));
                }

                string list = String.Join(", ", names);
                conditions.Add("(first_employee_id IN (" + list + ") OR second_employee_id IN (" + list + "))");
            }

            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<TeamConnection> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            return EnumerationResult<TeamConnection>.Create(query, page, total);
        }

        private TeamConnection FromReader(DbDataReader reader)
        {
            return new TeamConnection
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                FirstEmployeeId = reader["first_employee_id"].ToString()!,
                SecondEmployeeId = reader["second_employee_id"].ToString()!,
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                CreatedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["created_by_employee_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
