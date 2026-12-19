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
    /// Database operations for channel links (AG-16.3). The same SQL for both providers.
    /// </summary>
    internal sealed class ChatLinkMethods : IChatLinkMethods
    {
        private const string _Table = ChatLinksSchema.Table;
        private const string _Users = ChatLinksSchema.UsersTable;
        private readonly BlackBoxSqlDialect _Sql;

        internal ChatLinkMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ChatLink> CreateAsync(ChatLink link, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(link);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, connection_id, channel_id, channel_name, kind, employee_id, lineage_id, posters, listen, show, "
                        + "has_outside_people, outsiders_may_wake, enabled, created_by_user_id, answer_kinds, created_utc, last_update_utc) "
                        + "VALUES (@id, @tenant_id, @connection_id, @channel_id, @channel_name, @kind, @employee_id, @lineage_id, @posters, @listen, @show, "
                        + "@has_outside_people, @outsiders_may_wake, @enabled, @created_by_user_id, @answer_kinds, @created_utc, @last_update_utc);", cmd => Bind(cmd, link), token).ConfigureAwait(false);
                await WriteUsersAsync(conn, tx, link, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return link;
        }

        /// <inheritdoc />
        public async Task<ChatLink?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<ChatLink> links = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id ORDER BY created_utc, id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false);
            await ReadUsersAsync(links, token).ConfigureAwait(false);
            return links.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<ChatLink>> EnumerateByChannelAsync(string connectionId, string channelId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            List<ChatLink> links = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id ORDER BY created_utc, id;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
            }, FromReader, token).ConfigureAwait(false);
            await ReadUsersAsync(links, token).ConfigureAwait(false);
            return links;
        }

        /// <inheritdoc />
        public async Task<ChatLink> UpdateAsync(ChatLink link, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(link);
            link.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET channel_name = @channel_name, employee_id = @employee_id, lineage_id = @lineage_id, posters = @posters, "
                    + "listen = @listen, show = @show, has_outside_people = @has_outside_people, outsiders_may_wake = @outsiders_may_wake, enabled = @enabled, answer_kinds = @answer_kinds, last_update_utc = @last_update_utc WHERE id = @id;", cmd => Bind(cmd, link), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Users + " WHERE link_id = @id;", cmd => _Sql.Add(cmd, "@id", link.Id), token).ConfigureAwait(false);
                await WriteUsersAsync(conn, tx, link, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return link;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ChatLink>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? connectionId, string? employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.BindTo(tenantId, connectionId, employeeId);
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

            if (!String.IsNullOrEmpty(employeeId))
            {
                conditions.Add("employee_id = @employee_id");
                parameters.Add(new QueryParameter("@employee_id", employeeId));
            }

            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<ChatLink> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            await ReadUsersAsync(page, token).ConfigureAwait(false);
            return EnumerationResult<ChatLink>.Create(query, page, total);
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
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Users + " WHERE link_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + ChatThreadsSchema.Table + " WHERE link_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private async Task WriteUsersAsync(DbConnection conn, DbTransaction tx, ChatLink link, CancellationToken token)
        {
            foreach (string userId in link.UserIds.Distinct(StringComparer.Ordinal))
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Users + " (link_id, user_id) VALUES (@link_id, @user_id);", cmd =>
                {
                    _Sql.Add(cmd, "@link_id", link.Id);
                    _Sql.Add(cmd, "@user_id", userId);
                }, token).ConfigureAwait(false);
            }
        }

        private async Task ReadUsersAsync(List<ChatLink> links, CancellationToken token)
        {
            foreach (ChatLink link in links.Where(l => l.Posters == ChatPostersEnum.NamedPeople))
                link.UserIds = await _Sql.QueryAsync("SELECT user_id FROM " + _Users + " WHERE link_id = @id ORDER BY user_id;", cmd => _Sql.Add(cmd, "@id", link.Id), r => r["user_id"].ToString()!, token).ConfigureAwait(false);
        }

        private void Bind(DbCommand cmd, ChatLink link)
        {
            _Sql.Add(cmd, "@id", link.Id);
            _Sql.Add(cmd, "@tenant_id", link.TenantId);
            _Sql.Add(cmd, "@connection_id", link.ConnectionId);
            _Sql.Add(cmd, "@channel_id", link.ChannelId);
            _Sql.Add(cmd, "@channel_name", link.ChannelName);
            _Sql.Add(cmd, "@kind", link.Kind.ToString());
            _Sql.Add(cmd, "@employee_id", link.EmployeeId);
            _Sql.Add(cmd, "@lineage_id", link.LineageId);
            _Sql.Add(cmd, "@posters", link.Posters.ToString());
            _Sql.Add(cmd, "@listen", link.Listen.ToString());
            _Sql.Add(cmd, "@show", link.Show.ToString());
            _Sql.Add(cmd, "@has_outside_people", link.HasOutsidePeople ? 1 : 0);
            _Sql.Add(cmd, "@outsiders_may_wake", link.OutsidersMayWake ? 1 : 0);
            _Sql.Add(cmd, "@enabled", link.Enabled ? 1 : 0);
            _Sql.Add(cmd, "@created_by_user_id", link.CreatedByUserId);
            _Sql.Add(cmd, "@answer_kinds", link.AnswerKinds.Count == 0 ? null : String.Join(",", link.AnswerKinds));
            _Sql.AddDate(cmd, "@created_utc", link.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", link.LastUpdateUtc);
        }

        private ChatLink FromReader(DbDataReader reader)
        {
            return new ChatLink
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                ConnectionId = reader["connection_id"].ToString()!,
                ChannelId = reader["channel_id"].ToString()!,
                ChannelName = BlackBoxSqlDialect.ReadString(reader["channel_name"]),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], ChatLinkKindEnum.Office),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                Posters = BlackBoxSqlDialect.ReadEnum(reader["posters"], ChatPostersEnum.NamedPeople),
                Listen = BlackBoxSqlDialect.ReadEnum(reader["listen"], ChatListenEnum.Mentions),
                Show = BlackBoxSqlDialect.ReadEnum(reader["show"], ChatShowEnum.Summaries),
                HasOutsidePeople = BlackBoxSqlDialect.ReadBool(reader["has_outside_people"], false),
                OutsidersMayWake = BlackBoxSqlDialect.ReadBool(reader["outsiders_may_wake"], false),
                Enabled = BlackBoxSqlDialect.ReadBool(reader["enabled"], false),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                AnswerKinds = (BlackBoxSqlDialect.ReadString(reader["answer_kinds"]) ?? String.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
