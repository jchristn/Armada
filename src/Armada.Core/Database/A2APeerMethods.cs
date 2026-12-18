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
    /// Peers and their scopes, the same SQL for both providers.
    /// </summary>
    internal sealed class A2APeerMethods : IA2APeerMethods
    {
        private const string _Table = A2APeersSchema.PeersTable;
        private const string _Scopes = A2APeersSchema.ScopesTable;
        private const string _Tasks = AgentTasksSchema.TasksTable;
        private const string _EmployeeScope = "Employee";
        private const string _DutyScope = "Duty";
        private static readonly string[] _OpenStates = { nameof(AgentTaskStateEnum.Submitted), nameof(AgentTaskStateEnum.Working), nameof(AgentTaskStateEnum.InputRequired), nameof(AgentTaskStateEnum.AuthRequired) };
        private readonly BlackBoxSqlDialect _Sql;

        internal A2APeerMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<A2APeer> CreateAsync(A2APeer peer, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(peer);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, name, description, state, secret_id, credential_preview, "
                    + "tasks_per_hour, tasks_at_once, tasks_per_day, created_by_user_id, last_seen_utc, created_utc, last_update_utc) VALUES (@id, @tenant_id, @name, @description, @state, "
                    + "@secret_id, @credential_preview, @tasks_per_hour, @tasks_at_once, @tasks_per_day, @created_by_user_id, @last_seen_utc, @created_utc, @last_update_utc);",
                    cmd => Bind(cmd, peer), token).ConfigureAwait(false);
                await WriteScopesAsync(conn, tx, peer, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return peer;
        }

        /// <inheritdoc />
        public async Task<A2APeer?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            A2APeer? peer = (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
            if (peer != null) await ReadScopesAsync(new List<A2APeer> { peer }, token).ConfigureAwait(false);
            return peer;
        }

        /// <inheritdoc />
        public async Task<A2APeer?> ReadBySecretIdAsync(string secretId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(secretId)) throw new ArgumentNullException(nameof(secretId));
            A2APeer? peer = (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE secret_id = @secret_id;", cmd => _Sql.Add(cmd, "@secret_id", secretId), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
            if (peer != null) await ReadScopesAsync(new List<A2APeer> { peer }, token).ConfigureAwait(false);
            return peer;
        }

        /// <inheritdoc />
        public async Task<A2APeer> UpdateAsync(A2APeer peer, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(peer);
            peer.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET name = @name, description = @description, state = @state, tasks_per_hour = @tasks_per_hour, "
                    + "tasks_at_once = @tasks_at_once, tasks_per_day = @tasks_per_day, last_update_utc = @last_update_utc WHERE id = @id;", cmd => Bind(cmd, peer), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Scopes + " WHERE peer_id = @id;", cmd => _Sql.Add(cmd, "@id", peer.Id), token).ConfigureAwait(false);
                await WriteScopesAsync(conn, tx, peer, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return peer;
        }

        /// <inheritdoc />
        public async Task TouchAsync(string id, DateTime whenUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_seen_utc = @when WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.AddDate(cmd, "@when", whenUtc);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<A2APeer>> EnumeratePageAsync(EnumerationQuery query, string tenantId, A2APeerStateEnum? state, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            query.BindTo(tenantId, state?.ToString());
            List<string> conditions = new List<string> { "tenant_id = @tenant_id", state.HasValue ? "state = @state" : "state <> @state" };
            List<QueryParameter> parameters = new List<QueryParameter>
            {
                new QueryParameter("@tenant_id", tenantId),
                new QueryParameter("@state", (state ?? A2APeerStateEnum.Removed).ToString())
            };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<A2APeer> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            await ReadScopesAsync(page, token).ConfigureAwait(false);
            return EnumerationResult<A2APeer>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<int> CountLiveAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE tenant_id = @tenant_id AND state <> @removed;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@removed", nameof(A2APeerStateEnum.Removed));
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task SetTaskPeerAsync(string taskId, string peerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(taskId)) throw new ArgumentNullException(nameof(taskId));
            if (String.IsNullOrEmpty(peerId)) throw new ArgumentNullException(nameof(peerId));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Tasks + " SET caller_peer_id = @peer WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", taskId);
                _Sql.Add(cmd, "@peer", peerId);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> CountTasksSinceAsync(string peerId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(peerId)) throw new ArgumentNullException(nameof(peerId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Tasks + " WHERE caller_peer_id = @peer AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@peer", peerId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> CountOpenTasksAsync(string peerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(peerId)) throw new ArgumentNullException(nameof(peerId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Tasks + " WHERE caller_peer_id = @peer AND state IN (@s0, @s1, @s2, @s3);", cmd =>
            {
                _Sql.Add(cmd, "@peer", peerId);
                for (int i = 0; i < _OpenStates.Length; i++) _Sql.Add(cmd, "@s" + i, _OpenStates[i]);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> CountTenantTasksSinceAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Tasks + " WHERE tenant_id = @tenant_id AND caller_peer_id IS NOT NULL AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token).ConfigureAwait(false);
        }

        private void Bind(DbCommand cmd, A2APeer peer)
        {
            _Sql.Add(cmd, "@id", peer.Id);
            _Sql.Add(cmd, "@tenant_id", peer.TenantId);
            _Sql.Add(cmd, "@name", peer.Name);
            _Sql.Add(cmd, "@description", peer.Description);
            _Sql.Add(cmd, "@state", peer.State.ToString());
            _Sql.Add(cmd, "@secret_id", peer.SecretId);
            _Sql.Add(cmd, "@credential_preview", peer.CredentialPreview);
            _Sql.Add(cmd, "@tasks_per_hour", peer.TasksPerHour);
            _Sql.Add(cmd, "@tasks_at_once", peer.TasksAtOnce);
            _Sql.Add(cmd, "@tasks_per_day", peer.TasksPerDay);
            _Sql.Add(cmd, "@created_by_user_id", peer.CreatedByUserId);
            _Sql.AddDate(cmd, "@last_seen_utc", peer.LastSeenUtc);
            _Sql.AddDate(cmd, "@created_utc", peer.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", peer.LastUpdateUtc);
        }

        private async Task WriteScopesAsync(DbConnection conn, DbTransaction tx, A2APeer peer, CancellationToken token)
        {
            List<KeyValuePair<string, string>> scopes = peer.Employees.Distinct(StringComparer.Ordinal).Select(e => new KeyValuePair<string, string>(_EmployeeScope, e))
                .Concat(peer.Duties.Distinct().Select(d => new KeyValuePair<string, string>(_DutyScope, d.ToString()))).ToList();
            foreach (KeyValuePair<string, string> scope in scopes)
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Scopes + " (id, peer_id, kind, value, created_utc) VALUES (@id, @peer_id, @kind, @value, @created_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", Constants.IdGenerator.GenerateKSortable(Constants.PeerScopeIdPrefix, 24));
                    _Sql.Add(cmd, "@peer_id", peer.Id);
                    _Sql.Add(cmd, "@kind", scope.Key);
                    _Sql.Add(cmd, "@value", scope.Value);
                    _Sql.AddDate(cmd, "@created_utc", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
            }
        }

        private async Task ReadScopesAsync(List<A2APeer> peers, CancellationToken token)
        {
            foreach (A2APeer peer in peers)
            {
                List<KeyValuePair<string, string>> rows = await _Sql.QueryAsync("SELECT kind, value FROM " + _Scopes + " WHERE peer_id = @id ORDER BY created_utc, id;",
                    cmd => _Sql.Add(cmd, "@id", peer.Id), r => new KeyValuePair<string, string>(r["kind"].ToString()!, r["value"].ToString()!), token).ConfigureAwait(false);
                peer.Employees = rows.Where(r => r.Key == _EmployeeScope).Select(r => r.Value).ToList();
                peer.Duties = rows.Where(r => r.Key == _DutyScope && Enum.TryParse(r.Value, out DutyEnum _)).Select(r => Enum.Parse<DutyEnum>(r.Value)).ToList();
            }
        }

        private A2APeer FromReader(DbDataReader reader)
        {
            return new A2APeer
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Name = reader["name"].ToString()!,
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], A2APeerStateEnum.Suspended),
                SecretId = reader["secret_id"].ToString()!,
                CredentialPreview = BlackBoxSqlDialect.ReadString(reader["credential_preview"]),
                TasksPerHour = (int)BlackBoxSqlDialect.ReadLong(reader["tasks_per_hour"], 60),
                TasksAtOnce = (int)BlackBoxSqlDialect.ReadLong(reader["tasks_at_once"], 5),
                TasksPerDay = (int)BlackBoxSqlDialect.ReadLong(reader["tasks_per_day"], 500),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                LastSeenUtc = _Sql.ReadDate(reader["last_seen_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
