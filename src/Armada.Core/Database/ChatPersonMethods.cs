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
    /// Database operations for linked chat accounts (AG-16.4) and the one-time codes they are linked with. The same SQL for both providers.
    /// </summary>
    internal sealed class ChatPersonMethods : IChatPersonMethods
    {
        private const string _Table = ChatPeopleSchema.Table;
        private const string _Codes = ChatPeopleSchema.CodesTable;
        private readonly BlackBoxSqlDialect _Sql;

        internal ChatPersonMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ChatPerson> CreateAsync(ChatPerson person, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(person);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, connection_id, account_id, account_name, user_id, direct_channel_id, last_seen_utc, created_utc) "
                        + "VALUES (@id, @tenant_id, @connection_id, @account_id, @account_name, @user_id, @direct_channel_id, @last_seen_utc, @created_utc);", cmd => Bind(cmd, person), token), token).ConfigureAwait(false);
            return person;
        }

        /// <inheritdoc />
        public async Task<ChatPerson?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ChatPerson?> ReadByAccountAsync(string connectionId, string accountId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(accountId)) throw new ArgumentNullException(nameof(accountId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND account_id = @account_id;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@account_id", accountId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ChatPerson>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? connectionId, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.BindTo(tenantId, connectionId, userId);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (tenantId != null)
            {
                conditions.Add("tenant_id = @tenant_id");
                parameters.Add(new QueryParameter("@tenant_id", tenantId));
            }

            if (!String.IsNullOrEmpty(connectionId))
            {
                conditions.Add("connection_id = @connection_id");
                parameters.Add(new QueryParameter("@connection_id", connectionId));
            }

            if (!String.IsNullOrEmpty(userId))
            {
                conditions.Add("user_id = @user_id");
                parameters.Add(new QueryParameter("@user_id", userId));
            }

            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<ChatPerson> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            return EnumerationResult<ChatPerson>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task TouchAsync(string id, DateTime nowUtc, string? directChannelId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_seen_utc = @now, direct_channel_id = COALESCE(@direct_channel_id, direct_channel_id) WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@direct_channel_id", directChannelId);
                _Sql.Add(cmd, "@id", id);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<ChatPerson>> EnumerateStaleNamesAsync(string connectionId, DateTime namedBeforeUtc, DateTime missedBeforeUtc, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND (name_checked_utc IS NULL OR name_checked_utc < @named OR (account_name IS NULL AND name_checked_utc < @missed)) ORDER BY name_checked_utc, id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.AddDate(cmd, "@named", namedBeforeUtc);
                _Sql.AddDate(cmd, "@missed", missedBeforeUtc);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task RecordNameAsync(string id, string? accountName, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET account_name = COALESCE(@account_name, account_name), name_checked_utc = @now WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@account_name", accountName);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task CreateCodeAsync(ChatLinkCode code, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(code);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Codes + " WHERE expires_utc < @now OR (connection_id = @connection_id AND user_id = @user_id);", cmd =>
                {
                    _Sql.Add(cmd, "@connection_id", code.ConnectionId);
                    _Sql.Add(cmd, "@user_id", code.UserId);
                    _Sql.AddDate(cmd, "@now", nowUtc);
                }, token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Codes + " (id, tenant_id, connection_id, user_id, code_hash, expires_utc, created_utc) "
                        + "VALUES (@id, @tenant_id, @connection_id, @user_id, @code_hash, @expires_utc, @created_utc);", cmd => Bind(cmd, code), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ChatLinkCode?> TakeCodeAsync(string connectionId, string codeHash, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(codeHash)) throw new ArgumentNullException(nameof(codeHash));
            ChatLinkCode? taken = null;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                taken = null;
                ChatLinkCode? found = (await _Sql.QueryAsync(conn, tx, "SELECT * FROM " + _Codes + " WHERE connection_id = @connection_id AND code_hash = @code_hash;", cmd =>
                {
                    _Sql.Add(cmd, "@connection_id", connectionId);
                    _Sql.Add(cmd, "@code_hash", codeHash);
                }, CodeFromReader, token).ConfigureAwait(false)).FirstOrDefault();
                if (found == null) return;
                int deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Codes + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", found.Id), token).ConfigureAwait(false);
                if (deleted == 1 && found.ExpiresUtc > nowUtc) taken = found;
            }, token).ConfigureAwait(false);
            return taken;
        }

        private void Bind(DbCommand cmd, ChatPerson person)
        {
            _Sql.Add(cmd, "@id", person.Id);
            _Sql.Add(cmd, "@tenant_id", person.TenantId);
            _Sql.Add(cmd, "@connection_id", person.ConnectionId);
            _Sql.Add(cmd, "@account_id", person.AccountId);
            _Sql.Add(cmd, "@account_name", person.AccountName);
            _Sql.Add(cmd, "@user_id", person.UserId);
            _Sql.Add(cmd, "@direct_channel_id", person.DirectChannelId);
            _Sql.AddDate(cmd, "@last_seen_utc", person.LastSeenUtc);
            _Sql.AddDate(cmd, "@created_utc", person.CreatedUtc);
        }

        private void Bind(DbCommand cmd, ChatLinkCode code)
        {
            _Sql.Add(cmd, "@id", code.Id);
            _Sql.Add(cmd, "@tenant_id", code.TenantId);
            _Sql.Add(cmd, "@connection_id", code.ConnectionId);
            _Sql.Add(cmd, "@user_id", code.UserId);
            _Sql.Add(cmd, "@code_hash", code.CodeHash);
            _Sql.AddDate(cmd, "@expires_utc", code.ExpiresUtc);
            _Sql.AddDate(cmd, "@created_utc", code.CreatedUtc);
        }

        private ChatPerson FromReader(DbDataReader reader)
        {
            return new ChatPerson
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                ConnectionId = reader["connection_id"].ToString()!,
                AccountId = reader["account_id"].ToString()!,
                AccountName = BlackBoxSqlDialect.ReadString(reader["account_name"]),
                UserId = reader["user_id"].ToString()!,
                DirectChannelId = BlackBoxSqlDialect.ReadString(reader["direct_channel_id"]),
                LastSeenUtc = _Sql.ReadDate(reader["last_seen_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }

        private ChatLinkCode CodeFromReader(DbDataReader reader)
        {
            return new ChatLinkCode
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                ConnectionId = reader["connection_id"].ToString()!,
                UserId = reader["user_id"].ToString()!,
                CodeHash = reader["code_hash"].ToString()!,
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]) ?? DateTime.UtcNow,
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
