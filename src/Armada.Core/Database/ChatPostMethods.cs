namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// Database operations for what Armada posts to a chat (AG-16.13). The same SQL for both providers.
    /// </summary>
    internal sealed class ChatPostMethods : IChatPostMethods
    {
        private const string _Table = ChatPostsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal ChatPostMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateAsync(ChatPost post, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(post);
            int added = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => added = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, connection_id, link_id, channel_id, thread_id, source_key, text, mentions, thread_post_id, message_thread_id, item_id, card, card_version, card_open, update_due_utc, employee_id, author_name, lineage_id, "
                        + "conversation_id, state, attempts, next_attempt_utc, provider_message_id, error_code, error, created_utc, sent_utc) "
                        + "VALUES (@id, @tenant_id, @connection_id, @link_id, @channel_id, @thread_id, @source_key, @text, @mentions, @thread_post_id, @message_thread_id, @item_id, @card, @card_version, @card_open, @update_due_utc, @employee_id, @author_name, "
                        + "@lineage_id, @conversation_id, @state, @attempts, @next_attempt_utc, @provider_message_id, @error_code, @error, @created_utc, "
                        + "@sent_utc) ON CONFLICT (connection_id, source_key) DO NOTHING;",
                cmd => Bind(cmd, post), token).ConfigureAwait(false), token).ConfigureAwait(false);
            return added > 0;
        }

        /// <inheritdoc />
        public async Task<ChatPost?> ReadAsync(string tenantId, string id, CancellationToken token = default)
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
        public async Task<List<ChatPost>> EnumerateByStateAsync(string connectionId, ChatPostStateEnum state, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND state = @state ORDER BY created_utc, id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@state", state.ToString());
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ChatPost>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? connectionId, ChatPostStateEnum? state, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.BindTo(tenantId, connectionId, state?.ToString());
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

            if (state.HasValue)
            {
                conditions.Add("state = @state");
                parameters.Add(new QueryParameter("@state", state.Value.ToString()));
            }

            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<ChatPost> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            return EnumerationResult<ChatPost>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task UpdateAsync(ChatPost post, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(post);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET state = @state, thread_id = @thread_id, attempts = @attempts, next_attempt_utc = @next_attempt_utc, "
                + "provider_message_id = @provider_message_id, error_code = @error_code, error = @error, sent_utc = @sent_utc WHERE id = @id;", cmd => Bind(cmd, post), token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> IsOwnAsync(string connectionId, string channelId, string messageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (String.IsNullOrEmpty(messageId)) throw new ArgumentNullException(nameof(messageId));
            return await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id AND provider_message_id = @message_id;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.Add(cmd, "@message_id", messageId);
            }, token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public async Task<int> CountSentSinceAsync(string connectionId, string channelId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id AND sent_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> CountInThreadAsync(string connectionId, string channelId, string threadId, DateTime? sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (String.IsNullOrEmpty(threadId)) throw new ArgumentNullException(nameof(threadId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id AND thread_id = @thread_id AND employee_id IS NOT NULL "
                + "AND (source_key IS NULL OR (source_key NOT LIKE '%#%' AND source_key NOT LIKE 'feed:%')) AND sent_utc IS NOT NULL" + (sinceUtc == null ? "" : " AND sent_utc > @since") + ";", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.Add(cmd, "@thread_id", threadId);
                if (sinceUtc != null) _Sql.AddDate(cmd, "@since", sinceUtc.Value);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> CountByEmployeeSinceAsync(string linkId, string employeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(linkId)) throw new ArgumentNullException(nameof(linkId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE link_id = @link_id AND employee_id = @employee_id AND source_key LIKE '" + ChatVoice.KeyPrefix + "%' AND source_key NOT LIKE '%#%' AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@link_id", linkId);
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ChatPost?> ReadByMessageAsync(string connectionId, string channelId, string messageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (String.IsNullOrEmpty(messageId)) throw new ArgumentNullException(nameof(messageId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id AND provider_message_id = @message_id;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.Add(cmd, "@message_id", messageId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ChatPost?> ReadBySourceAsync(string connectionId, string sourceKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(sourceKey)) throw new ArgumentNullException(nameof(sourceKey));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND source_key = @source_key;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@source_key", sourceKey);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ChatPost?> ReadFirstOfMessageThreadAsync(string messageThreadId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(messageThreadId)) throw new ArgumentNullException(nameof(messageThreadId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE message_thread_id = @message_thread_id ORDER BY created_utc, id" + _Sql.Page(0, 1) + ";",
                cmd => _Sql.Add(cmd, "@message_thread_id", messageThreadId), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<string>> EnumerateSpeakersAsync(string linkId, string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(linkId)) throw new ArgumentNullException(nameof(linkId));
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return await _Sql.QueryAsync("SELECT employee_id FROM " + _Table + " WHERE link_id = @link_id AND lineage_id = @lineage_id AND employee_id IS NOT NULL GROUP BY employee_id ORDER BY MAX(created_utc) DESC;", cmd =>
            {
                _Sql.Add(cmd, "@link_id", linkId);
                _Sql.Add(cmd, "@lineage_id", lineageId);
            }, reader => reader["employee_id"].ToString()!, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<ChatPost>> EnumerateOpenCardsAsync(string linkId, string channelId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(linkId)) throw new ArgumentNullException(nameof(linkId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE link_id = @link_id AND channel_id = @channel_id AND card_open = 1 ORDER BY created_utc, id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@link_id", linkId);
                _Sql.Add(cmd, "@channel_id", channelId);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> CountCardsAsync(string linkId, string channelId, string itemId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(linkId)) throw new ArgumentNullException(nameof(linkId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (String.IsNullOrEmpty(itemId)) throw new ArgumentNullException(nameof(itemId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE link_id = @link_id AND item_id = @item_id AND channel_id = @channel_id;", cmd =>
            {
                _Sql.Add(cmd, "@link_id", linkId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.Add(cmd, "@item_id", itemId);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> SaveCardAsync(ChatPost post, int seenVersion, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(post);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET text = @text, card = @card, card_version = @card_version, card_open = @card_open, "
                + "update_due_utc = @update_due_utc WHERE id = @id AND card_open = 1 AND card_version = @seen_version;", cmd =>
            {
                Bind(cmd, post);
                _Sql.Add(cmd, "@seen_version", seenVersion);
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task<List<ChatPost>> EnumerateUpdatesDueAsync(string connectionId, DateTime nowUtc, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND update_due_utc <= @now AND state = 'Sent' ORDER BY update_due_utc, id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task RecordUpdateAsync(string id, int shownVersion, DateTime? nextUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET update_due_utc = @next WHERE id = @id AND card_version = @version;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@version", shownVersion);
                _Sql.AddDate(cmd, "@next", nextUtc);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> DeleteFinishedBeforeAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE created_utc < @before AND state IN ('Sent', 'Undelivered');", cmd =>
            {
                _Sql.AddDate(cmd, "@before", beforeUtc);
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed;
        }

        private void Bind(DbCommand cmd, ChatPost post)
        {
            _Sql.Add(cmd, "@id", post.Id);
            _Sql.Add(cmd, "@tenant_id", post.TenantId);
            _Sql.Add(cmd, "@connection_id", post.ConnectionId);
            _Sql.Add(cmd, "@link_id", post.LinkId);
            _Sql.Add(cmd, "@channel_id", post.ChannelId);
            _Sql.Add(cmd, "@thread_id", post.ThreadId);
            _Sql.Add(cmd, "@source_key", post.SourceKey);
            _Sql.Add(cmd, "@text", post.Text);
            _Sql.Add(cmd, "@mentions", post.Mentions.Count == 0 ? null : JsonSerializer.Serialize(post.Mentions));
            _Sql.Add(cmd, "@thread_post_id", post.ThreadPostId);
            _Sql.Add(cmd, "@message_thread_id", post.MessageThreadId);
            _Sql.Add(cmd, "@item_id", post.ItemId);
            _Sql.Add(cmd, "@card", post.Card == null ? null : JsonSerializer.Serialize(post.Card));
            _Sql.Add(cmd, "@card_version", post.CardVersion);
            _Sql.Add(cmd, "@card_open", post.CardOpen ? 1 : 0);
            _Sql.AddDate(cmd, "@update_due_utc", post.UpdateDueUtc);
            _Sql.Add(cmd, "@employee_id", post.EmployeeId);
            _Sql.Add(cmd, "@author_name", post.AuthorName);
            _Sql.Add(cmd, "@lineage_id", post.LineageId);
            _Sql.Add(cmd, "@conversation_id", post.ConversationId);
            _Sql.Add(cmd, "@state", post.State.ToString());
            _Sql.Add(cmd, "@attempts", post.Attempts);
            _Sql.AddDate(cmd, "@next_attempt_utc", post.NextAttemptUtc);
            _Sql.Add(cmd, "@provider_message_id", post.ProviderMessageId);
            _Sql.Add(cmd, "@error_code", post.ErrorCode);
            _Sql.Add(cmd, "@error", post.Error);
            _Sql.AddDate(cmd, "@created_utc", post.CreatedUtc);
            _Sql.AddDate(cmd, "@sent_utc", post.SentUtc);
        }

        private static ChatCard? ReadCard(string? text)
        {
            return String.IsNullOrEmpty(text) ? null : JsonSerializer.Deserialize<ChatCard>(text);
        }

        private static List<ChatMention> ReadMentions(string? text)
        {
            return text == null ? new List<ChatMention>() : JsonSerializer.Deserialize<List<ChatMention>>(text) ?? new List<ChatMention>();
        }

        private ChatPost FromReader(DbDataReader reader)
        {
            return new ChatPost
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                ConnectionId = reader["connection_id"].ToString()!,
                LinkId = BlackBoxSqlDialect.ReadString(reader["link_id"]),
                ChannelId = reader["channel_id"].ToString()!,
                ThreadId = BlackBoxSqlDialect.ReadString(reader["thread_id"]),
                SourceKey = BlackBoxSqlDialect.ReadString(reader["source_key"]),
                Text = reader["text"].ToString()!,
                Mentions = ReadMentions(BlackBoxSqlDialect.ReadString(reader["mentions"])),
                ThreadPostId = BlackBoxSqlDialect.ReadString(reader["thread_post_id"]),
                MessageThreadId = BlackBoxSqlDialect.ReadString(reader["message_thread_id"]),
                ItemId = BlackBoxSqlDialect.ReadString(reader["item_id"]),
                Card = ReadCard(BlackBoxSqlDialect.ReadString(reader["card"])),
                CardVersion = Convert.ToInt32(reader["card_version"], CultureInfo.InvariantCulture),
                CardOpen = BlackBoxSqlDialect.ReadBool(reader["card_open"], false),
                UpdateDueUtc = _Sql.ReadDate(reader["update_due_utc"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                AuthorName = BlackBoxSqlDialect.ReadString(reader["author_name"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ChatPostStateEnum.Undelivered),
                Attempts = (int)BlackBoxSqlDialect.ReadLong(reader["attempts"], 0),
                NextAttemptUtc = _Sql.ReadDate(reader["next_attempt_utc"]) ?? DateTime.UtcNow,
                ProviderMessageId = BlackBoxSqlDialect.ReadString(reader["provider_message_id"]),
                ErrorCode = BlackBoxSqlDialect.ReadString(reader["error_code"]),
                Error = BlackBoxSqlDialect.ReadString(reader["error"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                SentUtc = _Sql.ReadDate(reader["sent_utc"])
            };
        }
    }
}
