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
    /// Database operations for what arrived from a chat (AG-16.13). The same SQL for both providers.
    /// </summary>
    internal sealed class ChatEventMethods : IChatEventMethods
    {
        private const string _Table = ChatEventsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal ChatEventMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateAsync(ChatEvent chatEvent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            int added = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => added = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, connection_id, event_key, kind, channel_id, thread_id, message_id, is_direct, account_id, account_name, text, "
                        + "mentioned, has_files, state, note, link_id, user_id, conversation_id, conversation_message_id, wake_id, edited_utc, deleted_utc, "
                        + "received_utc, handled_utc) "
                        + "VALUES (@id, @tenant_id, @connection_id, @event_key, @kind, @channel_id, @thread_id, @message_id, @is_direct, @account_id, "
                        + "@account_name, @text, @mentioned, @has_files, @state, @note, @link_id, @user_id, @conversation_id, @conversation_message_id, @wake_id, "
                        + "@edited_utc, @deleted_utc, @received_utc, @handled_utc) ON CONFLICT (connection_id, event_key) DO NOTHING;",
                cmd => Bind(cmd, chatEvent), token).ConfigureAwait(false), token).ConfigureAwait(false);
            return added > 0;
        }

        /// <inheritdoc />
        public async Task<List<ChatEvent>> EnumerateReceivedAsync(string connectionId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND state = @state ORDER BY received_utc, id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@state", nameof(ChatEventStateEnum.Received));
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ClaimAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET state = @handling WHERE id = @id AND state = @received;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@handling", nameof(ChatEventStateEnum.Handling));
                _Sql.Add(cmd, "@received", nameof(ChatEventStateEnum.Received));
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task UpdateAsync(ChatEvent chatEvent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET state = @state, account_name = @account_name, text = @text, note = @note, link_id = @link_id, user_id = @user_id, "
                + "conversation_id = @conversation_id, conversation_message_id = @conversation_message_id, edited_utc = @edited_utc, deleted_utc = @deleted_utc, handled_utc = @handled_utc WHERE id = @id;",
                cmd => Bind(cmd, chatEvent), token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ChatEvent?> ReadMessageAsync(string connectionId, string channelId, string messageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (String.IsNullOrEmpty(messageId)) throw new ArgumentNullException(nameof(messageId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id AND message_id = @message_id AND kind = 'Message';", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.Add(cmd, "@message_id", messageId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<ChatEvent>> EnumerateHandlingAsync(string connectionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND state = 'Handling' ORDER BY received_utc, id;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<ChatEvent>> EnumerateByMessagesAsync(IReadOnlyCollection<string> messageIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(messageIds);
            List<string> ids = messageIds.Where(id => !String.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).Take(500).ToList();
            if (ids.Count == 0) return new List<ChatEvent>();
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE conversation_message_id IN (" + String.Join(", ", ids.Select((_, i) => "@m" + i)) + ") ORDER BY received_utc, id;", cmd =>
            {
                for (int i = 0; i < ids.Count; i++) _Sql.Add(cmd, "@m" + i, ids[i]);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<ChatEvent>> EnumerateSaidSinceAsync(DateTime sinceUtc, int limit, CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE received_utc >= @since AND conversation_message_id IS NOT NULL ORDER BY received_utc DESC, id DESC" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<DateTime?> ReadLastInThreadAsync(string connectionId, string channelId, string threadId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (String.IsNullOrEmpty(threadId)) throw new ArgumentNullException(nameof(threadId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id AND (thread_id = @thread_id OR message_id = @thread_id) ORDER BY received_utc DESC LIMIT 1;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.Add(cmd, "@thread_id", threadId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault()?.ReceivedUtc;
        }

        /// <inheritdoc />
        public async Task<int> DeleteBeforeAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE received_utc < @before AND state NOT IN ('Received', 'Handling', 'Heard');", cmd =>
            {
                _Sql.AddDate(cmd, "@before", beforeUtc);
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public async Task<ChatEvent?> ReadAsync(string tenantId, string id, CancellationToken token = default)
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
        public Task<List<ChatHeard>> EnumerateHeardAsync(CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT tenant_id, link_id, MIN(received_utc) AS first_utc, MAX(received_utc) AS last_utc FROM " + _Table + " WHERE state = 'Heard' AND link_id IS NOT NULL GROUP BY tenant_id, link_id ORDER BY first_utc;", null, reader => new ChatHeard
            {
                TenantId = reader["tenant_id"].ToString()!,
                LinkId = reader["link_id"].ToString()!,
                FirstUtc = _Sql.ReadDate(reader["first_utc"]) ?? DateTime.MinValue,
                LastUtc = _Sql.ReadDate(reader["last_utc"]) ?? DateTime.MinValue
            }, token);
        }

        /// <inheritdoc />
        public Task<int> TakeHeardAsync(string linkId, string wakeId, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(linkId)) throw new ArgumentNullException(nameof(linkId));
            if (String.IsNullOrEmpty(wakeId)) throw new ArgumentNullException(nameof(wakeId));
            return ChangeAsync("UPDATE " + _Table + " SET state = 'Handled', wake_id = @wake_id, handled_utc = @now WHERE link_id = @link_id AND state = 'Heard';", cmd =>
            {
                _Sql.Add(cmd, "@link_id", linkId);
                _Sql.Add(cmd, "@wake_id", wakeId);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, token);
        }

        /// <inheritdoc />
        public Task<int> DropHeardAsync(string linkId, string note, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(linkId)) throw new ArgumentNullException(nameof(linkId));
            return ChangeAsync("UPDATE " + _Table + " SET state = 'Ignored', text = '', note = @note, handled_utc = @now WHERE link_id = @link_id AND state = 'Heard';", cmd =>
            {
                _Sql.Add(cmd, "@link_id", linkId);
                _Sql.Add(cmd, "@note", note);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, token);
        }

        /// <inheritdoc />
        public async Task<bool> TryEditHeardAsync(string id, string? text, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            string set = text == null ? "state = 'Ignored', text = '', note = 'Its writer deleted it before it was read.', deleted_utc = @now, handled_utc = @now" : "text = @text, edited_utc = @now";
            return await ChangeAsync("UPDATE " + _Table + " SET " + set + " WHERE id = @id AND state = 'Heard';", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                if (text != null) _Sql.Add(cmd, "@text", text);
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public async Task<List<ChatEvent>> EnumerateByWakeAsync(string wakeId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(wakeId)) throw new ArgumentNullException(nameof(wakeId));
            List<ChatEvent> newest = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE wake_id = @wake_id ORDER BY received_utc DESC, id DESC" + _Sql.Page(0, limit) + ";", cmd => _Sql.Add(cmd, "@wake_id", wakeId), FromReader, token).ConfigureAwait(false);
            newest.Reverse();
            return newest;
        }

        /// <inheritdoc />
        public Task<long> CountByWakeAsync(string wakeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(wakeId)) throw new ArgumentNullException(nameof(wakeId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE wake_id = @wake_id;", cmd => _Sql.Add(cmd, "@wake_id", wakeId), token);
        }

        private async Task<int> ChangeAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, sql, bind, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed;
        }

        private void Bind(DbCommand cmd, ChatEvent chatEvent)
        {
            _Sql.Add(cmd, "@id", chatEvent.Id);
            _Sql.Add(cmd, "@tenant_id", chatEvent.TenantId);
            _Sql.Add(cmd, "@connection_id", chatEvent.ConnectionId);
            _Sql.Add(cmd, "@event_key", chatEvent.EventKey);
            _Sql.Add(cmd, "@kind", chatEvent.Kind.ToString());
            _Sql.Add(cmd, "@channel_id", chatEvent.ChannelId);
            _Sql.Add(cmd, "@thread_id", chatEvent.ThreadId);
            _Sql.Add(cmd, "@message_id", chatEvent.MessageId);
            _Sql.Add(cmd, "@is_direct", chatEvent.IsDirect ? 1 : 0);
            _Sql.Add(cmd, "@account_id", chatEvent.AccountId);
            _Sql.Add(cmd, "@account_name", chatEvent.AccountName);
            _Sql.Add(cmd, "@text", chatEvent.Text);
            _Sql.Add(cmd, "@mentioned", chatEvent.Mentioned ? 1 : 0);
            _Sql.Add(cmd, "@has_files", chatEvent.HasFiles ? 1 : 0);
            _Sql.Add(cmd, "@state", chatEvent.State.ToString());
            _Sql.Add(cmd, "@note", chatEvent.Note);
            _Sql.Add(cmd, "@link_id", chatEvent.LinkId);
            _Sql.Add(cmd, "@user_id", chatEvent.UserId);
            _Sql.Add(cmd, "@conversation_id", chatEvent.ConversationId);
            _Sql.Add(cmd, "@conversation_message_id", chatEvent.ConversationMessageId);
            _Sql.Add(cmd, "@wake_id", chatEvent.WakeId);
            _Sql.AddDate(cmd, "@edited_utc", chatEvent.EditedUtc);
            _Sql.AddDate(cmd, "@deleted_utc", chatEvent.DeletedUtc);
            _Sql.AddDate(cmd, "@received_utc", chatEvent.ReceivedUtc);
            _Sql.AddDate(cmd, "@handled_utc", chatEvent.HandledUtc);
        }

        private ChatEvent FromReader(DbDataReader reader)
        {
            return new ChatEvent
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                ConnectionId = reader["connection_id"].ToString()!,
                EventKey = reader["event_key"].ToString()!,
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], ChatEventKindEnum.Message),
                ChannelId = reader["channel_id"].ToString()!,
                ThreadId = BlackBoxSqlDialect.ReadString(reader["thread_id"]),
                MessageId = reader["message_id"].ToString()!,
                IsDirect = BlackBoxSqlDialect.ReadBool(reader["is_direct"], false),
                AccountId = BlackBoxSqlDialect.ReadString(reader["account_id"]),
                AccountName = BlackBoxSqlDialect.ReadString(reader["account_name"]),
                Text = reader["text"].ToString()!,
                Mentioned = BlackBoxSqlDialect.ReadBool(reader["mentioned"], false),
                HasFiles = BlackBoxSqlDialect.ReadBool(reader["has_files"], false),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ChatEventStateEnum.Refused),
                Note = BlackBoxSqlDialect.ReadString(reader["note"]),
                LinkId = BlackBoxSqlDialect.ReadString(reader["link_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                ConversationMessageId = BlackBoxSqlDialect.ReadString(reader["conversation_message_id"]),
                WakeId = BlackBoxSqlDialect.ReadString(reader["wake_id"]),
                EditedUtc = _Sql.ReadDate(reader["edited_utc"]),
                DeletedUtc = _Sql.ReadDate(reader["deleted_utc"]),
                ReceivedUtc = _Sql.ReadDate(reader["received_utc"]) ?? DateTime.UtcNow,
                HandledUtc = _Sql.ReadDate(reader["handled_utc"])
            };
        }
    }
}
