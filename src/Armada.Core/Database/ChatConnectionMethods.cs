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
    using Armada.Core.Services.Chat.Slack;

    /// <summary>
    /// Database operations for chat connections (AG-16.2) and the lease of the one Admiral that holds each. The same SQL for both providers.
    /// </summary>
    internal sealed class ChatConnectionMethods : IChatConnectionMethods
    {
        private const string _Table = ChatConnectionsSchema.Table;
        private static readonly string[] _Children =
        {
            ChatLinksSchema.Table, ChatPeopleSchema.Table, ChatPeopleSchema.CodesTable, ChatThreadsSchema.Table, ChatEventsSchema.Table, ChatPostsSchema.Table
        };
        private readonly BlackBoxSqlDialect _Sql;

        internal ChatConnectionMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ChatConnection> CreateAsync(ChatConnection connection, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, name, provider, delivery, enabled, state, last_error, last_error_code, workspace_id, workspace_name, app_id, "
                        + "bot_user_id, secret_id, app_secret_id, service_url, missing_permissions, lease_owner, lease_until_utc, connected_utc, last_event_utc, "
                        + "created_by_user_id, created_utc, last_update_utc) "
                        + "VALUES (@id, @tenant_id, @name, @provider, @delivery, @enabled, @state, @last_error, @last_error_code, @workspace_id, @workspace_name, "
                        + "@app_id, @bot_user_id, @secret_id, @app_secret_id, @service_url, @missing_permissions, @lease_owner, @lease_until_utc, @connected_utc, "
                        + "@last_event_utc, @created_by_user_id, @created_utc, @last_update_utc);", cmd => Bind(cmd, connection), token), token).ConfigureAwait(false);
            return connection;
        }

        /// <inheritdoc />
        public async Task<ChatConnection?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ChatConnection?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND name = @name;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", name);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ChatConnection> UpdateAsync(ChatConnection connection, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            connection.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET name = @name, delivery = @delivery, enabled = @enabled, "
                + "state = @state, last_error = @last_error, last_error_code = @last_error_code, workspace_id = @workspace_id, app_id = @app_id, secret_id = @secret_id, "
                + "app_secret_id = @app_secret_id, last_update_utc = @last_update_utc WHERE id = @id;", cmd => Bind(cmd, connection), token), token).ConfigureAwait(false);
            return connection;
        }

        /// <inheritdoc />
        public async Task<bool> RecordStateAsync(ChatConnection connection, string owner, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            if (String.IsNullOrEmpty(owner)) throw new ArgumentNullException(nameof(owner));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET state = @state, last_error = @last_error, last_error_code = @last_error_code, "
                + "workspace_id = @workspace_id, workspace_name = @workspace_name, app_id = @app_id, bot_user_id = @bot_user_id, missing_permissions = @missing_permissions, connected_utc = @connected_utc WHERE id = @id AND lease_owner = @owner AND last_update_utc = @last_update_utc;", cmd =>
            {
                Bind(cmd, connection);
                _Sql.Add(cmd, "@owner", owner);
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task RecordEventAsync(string id, string? serviceUrl, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_event_utc = @now, service_url = COALESCE(@service_url, service_url) WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@service_url", serviceUrl);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> TryLeaseAsync(string id, string owner, DateTime nowUtc, DateTime untilUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (String.IsNullOrEmpty(owner)) throw new ArgumentNullException(nameof(owner));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET lease_owner = @owner, lease_until_utc = @until "
                + "WHERE id = @id AND enabled = 1 AND (lease_owner IS NULL OR lease_owner = @owner OR lease_until_utc IS NULL OR lease_until_utc < @now);", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@owner", owner);
                _Sql.AddDate(cmd, "@now", nowUtc);
                _Sql.AddDate(cmd, "@until", untilUtc);
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task ReleaseLeaseAsync(string id, string owner, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (String.IsNullOrEmpty(owner)) throw new ArgumentNullException(nameof(owner));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET lease_owner = NULL, lease_until_utc = NULL WHERE id = @id AND lease_owner = @owner;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@owner", owner);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<ChatConnection>> EnumerateEnabledAsync(CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE enabled = 1 ORDER BY created_utc, id;", null, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ChatConnection>> EnumerateAsync(EnumerationQuery query, string? tenantId, ChatProviderEnum? provider, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.BindTo(tenantId, provider?.ToString());
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (tenantId != null)
            {
                conditions.Add("tenant_id = @tenant_id");
                parameters.Add(new QueryParameter("@tenant_id", tenantId));
            }

            if (provider.HasValue)
            {
                conditions.Add("provider = @provider");
                parameters.Add(new QueryParameter("@provider", provider.Value.ToString()));
            }

            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<ChatConnection> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            return EnumerationResult<ChatConnection>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<int> CountAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE tenant_id = @tenant_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            bool deleted = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                }, token).ConfigureAwait(false) > 0;
                if (!deleted) return;
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + ChatLinksSchema.UsersTable + " WHERE link_id IN (SELECT id FROM " + ChatLinksSchema.Table + " WHERE connection_id = @id);", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
                foreach (string table in _Children)
                    await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE connection_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private void Bind(DbCommand cmd, ChatConnection connection)
        {
            _Sql.Add(cmd, "@id", connection.Id);
            _Sql.Add(cmd, "@tenant_id", connection.TenantId);
            _Sql.Add(cmd, "@name", connection.Name);
            _Sql.Add(cmd, "@provider", connection.Provider.ToString());
            _Sql.Add(cmd, "@delivery", connection.Delivery.ToString());
            _Sql.Add(cmd, "@enabled", connection.Enabled ? 1 : 0);
            _Sql.Add(cmd, "@state", connection.State.ToString());
            _Sql.Add(cmd, "@last_error", connection.LastError);
            _Sql.Add(cmd, "@last_error_code", connection.LastErrorCode);
            _Sql.Add(cmd, "@workspace_id", connection.WorkspaceId);
            _Sql.Add(cmd, "@workspace_name", connection.WorkspaceName);
            _Sql.Add(cmd, "@app_id", connection.AppId);
            _Sql.Add(cmd, "@bot_user_id", connection.BotUserId);
            _Sql.Add(cmd, "@secret_id", connection.SecretId);
            _Sql.Add(cmd, "@app_secret_id", connection.AppSecretId);
            _Sql.Add(cmd, "@service_url", connection.ServiceUrl);
            _Sql.Add(cmd, "@missing_permissions", connection.MissingPermissions.Count == 0 ? null : String.Join(",", connection.MissingPermissions.Select(p => p.Permission)));
            _Sql.Add(cmd, "@lease_owner", connection.LeaseOwner);
            _Sql.AddDate(cmd, "@lease_until_utc", connection.LeaseUntilUtc);
            _Sql.AddDate(cmd, "@connected_utc", connection.ConnectedUtc);
            _Sql.AddDate(cmd, "@last_event_utc", connection.LastEventUtc);
            _Sql.Add(cmd, "@created_by_user_id", connection.CreatedByUserId);
            _Sql.AddDate(cmd, "@created_utc", connection.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", connection.LastUpdateUtc);
        }

        private ChatConnection FromReader(DbDataReader reader)
        {
            ChatConnection connection = new ChatConnection
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                Name = reader["name"].ToString()!,
                Provider = BlackBoxSqlDialect.ReadEnum(reader["provider"], ChatProviderEnum.Slack),
                Delivery = BlackBoxSqlDialect.ReadEnum(reader["delivery"], ChatDeliveryEnum.Socket),
                Enabled = BlackBoxSqlDialect.ReadBool(reader["enabled"], false),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ChatConnectionStateEnum.Connecting),
                LastError = BlackBoxSqlDialect.ReadString(reader["last_error"]),
                LastErrorCode = BlackBoxSqlDialect.ReadString(reader["last_error_code"]),
                WorkspaceId = BlackBoxSqlDialect.ReadString(reader["workspace_id"]),
                WorkspaceName = BlackBoxSqlDialect.ReadString(reader["workspace_name"]),
                AppId = BlackBoxSqlDialect.ReadString(reader["app_id"]),
                BotUserId = BlackBoxSqlDialect.ReadString(reader["bot_user_id"]),
                SecretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]),
                AppSecretId = BlackBoxSqlDialect.ReadString(reader["app_secret_id"]),
                ServiceUrl = BlackBoxSqlDialect.ReadString(reader["service_url"]),
                MissingPermissions = SlackPermissions.Describe(BlackBoxSqlDialect.ReadString(reader["missing_permissions"])),
                LeaseOwner = BlackBoxSqlDialect.ReadString(reader["lease_owner"]),
                LeaseUntilUtc = _Sql.ReadDate(reader["lease_until_utc"]),
                ConnectedUtc = _Sql.ReadDate(reader["connected_utc"]),
                LastEventUtc = _Sql.ReadDate(reader["last_event_utc"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
            connection.HasCredentials = connection.SecretId != null && (connection.Provider != ChatProviderEnum.Slack || connection.AppSecretId != null);
            if (connection.Provider == ChatProviderEnum.Teams && connection.Delivery == ChatDeliveryEnum.Https) connection.InboundPath = "/api/v1/chat/connections/" + connection.Id + "/teams";
            return connection;
        }
    }
}
