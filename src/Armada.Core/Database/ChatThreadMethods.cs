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
    /// Database operations for threads of a chat (AG-16.5). The same SQL for both providers.
    /// </summary>
    internal sealed class ChatThreadMethods : IChatThreadMethods
    {
        private const string _Table = ChatThreadsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal ChatThreadMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ChatThread> CreateAsync(ChatThread thread, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(thread);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (id, tenant_id, connection_id, link_id, channel_id, thread_id, conversation_id, lineage_id, created_utc) "
                        + "VALUES (@id, @tenant_id, @connection_id, @link_id, @channel_id, @thread_id, @conversation_id, @lineage_id, @created_utc);", cmd => Bind(cmd, thread), token), token).ConfigureAwait(false);
            return thread;
        }

        /// <inheritdoc />
        public async Task<ChatThread?> ReadAsync(string connectionId, string channelId, string threadId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionId)) throw new ArgumentNullException(nameof(connectionId));
            if (String.IsNullOrEmpty(channelId)) throw new ArgumentNullException(nameof(channelId));
            if (String.IsNullOrEmpty(threadId)) throw new ArgumentNullException(nameof(threadId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE connection_id = @connection_id AND channel_id = @channel_id AND thread_id = @thread_id;", cmd =>
            {
                _Sql.Add(cmd, "@connection_id", connectionId);
                _Sql.Add(cmd, "@channel_id", channelId);
                _Sql.Add(cmd, "@thread_id", threadId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<ChatThread>> EnumerateByConversationAsync(string conversationId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE conversation_id = @conversation_id ORDER BY created_utc, id;", cmd =>
            {
                _Sql.Add(cmd, "@conversation_id", conversationId);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<ChatThread>> EnumerateByLineageAsync(string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE lineage_id = @lineage_id ORDER BY created_utc, id;", cmd =>
            {
                _Sql.Add(cmd, "@lineage_id", lineageId);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
            }, token), token).ConfigureAwait(false);
        }

        private void Bind(DbCommand cmd, ChatThread thread)
        {
            _Sql.Add(cmd, "@id", thread.Id);
            _Sql.Add(cmd, "@tenant_id", thread.TenantId);
            _Sql.Add(cmd, "@connection_id", thread.ConnectionId);
            _Sql.Add(cmd, "@link_id", thread.LinkId);
            _Sql.Add(cmd, "@channel_id", thread.ChannelId);
            _Sql.Add(cmd, "@thread_id", thread.ThreadId);
            _Sql.Add(cmd, "@conversation_id", thread.ConversationId);
            _Sql.Add(cmd, "@lineage_id", thread.LineageId);
            _Sql.AddDate(cmd, "@created_utc", thread.CreatedUtc);
        }

        private ChatThread FromReader(DbDataReader reader)
        {
            return new ChatThread
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                ConnectionId = reader["connection_id"].ToString()!,
                LinkId = reader["link_id"].ToString()!,
                ChannelId = reader["channel_id"].ToString()!,
                ThreadId = reader["thread_id"].ToString()!,
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
