namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using Armada.Core.Database;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// PostgreSQL implementation of conversation tool-call persistence.
    /// </summary>
    public class ConversationToolCallMethods : IConversationToolCallMethods
    {
        #region Private-Members

        private static readonly string _Insert = @"INSERT INTO conversation_tool_calls
            (id, tenant_id, user_id, message_id, conversation_id, call_id, tool_name, arguments_text, result_text, ok, elapsed_ms, permission_denied, created_utc, last_update_utc)
            VALUES
            (@id, @tenant_id, @user_id, @message_id, @conversation_id, @call_id, @tool_name, @arguments_text, @result_text, @ok, @elapsed_ms, @permission_denied, @created_utc, @last_update_utc);";

        private readonly string _ConnectionString;
        private readonly SemaphoreSlim? _WriteLock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public ConversationToolCallMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            _ConnectionString = driver.ConnectionString;
            _WriteLock = null;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<List<ConversationToolCall>> CreateManyAsync(List<ConversationToolCall> calls, CancellationToken token = default)
        {
            if (calls == null) throw new ArgumentNullException(nameof(calls));
            if (calls.Count == 0) return calls;

            DateTime now = DateTime.UtcNow;
            foreach (ConversationToolCall call in calls)
            {
                if (call == null) throw new ArgumentException("Tool calls must not contain null entries.", nameof(calls));
                if (String.IsNullOrEmpty(call.TenantId) || String.IsNullOrEmpty(call.ConversationId) || String.IsNullOrEmpty(call.MessageId))
                    throw new ArgumentException("TenantId, ConversationId, and MessageId are required on every tool call.", nameof(calls));
                call.LastUpdateUtc = now;
            }

            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                foreach (ConversationToolCall call in calls)
                {
                    token.ThrowIfCancellationRequested();
                    await PostgresqlCommandHelper.ExecuteAsync(conn, tx, _Insert, cmd => Bind(cmd, call), token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return calls;
        }

        /// <inheritdoc />
        public async Task<List<ConversationToolCall>> EnumerateByMessagesAsync(string tenantId, string conversationId, List<string> messageIds, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            List<ConversationToolCall> results = new List<ConversationToolCall>();
            if (messageIds == null || messageIds.Count == 0) return results;

            List<string> distinct = messageIds.Where(m => !String.IsNullOrEmpty(m)).Distinct(StringComparer.Ordinal).ToList();
            for (int start = 0; start < distinct.Count; start += 200)
            {
                List<string> chunk = distinct.Skip(start).Take(200).ToList();
                List<string> names = new List<string>();
                for (int i = 0; i < chunk.Count; i++) names.Add("@m" + i);

                List<ConversationToolCall> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                    "SELECT * FROM conversation_tool_calls WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id AND message_id IN (" + String.Join(", ", names) + ") ORDER BY created_utc ASC, id ASC;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        PostgresqlCommandHelper.Add(cmd, "@conversation_id", conversationId);
                        for (int i = 0; i < chunk.Count; i++) PostgresqlCommandHelper.Add(cmd, "@m" + i, chunk[i]);
                    }, FromReader, token).ConfigureAwait(false);
                results.AddRange(rows);
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ConversationToolCall>> EnumeratePageByMessageAsync(string tenantId, string conversationId, string messageId, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            if (String.IsNullOrEmpty(messageId)) throw new ArgumentNullException(nameof(messageId));
            if (query == null) throw new ArgumentNullException(nameof(query));
            string where = " WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id AND message_id = @message_id";
            KeysetPage page = new KeysetPage("conversation_tool_calls", query, QueryBinding.Of(query, new string?[] { tenantId, conversationId, messageId }), "created_utc", query.Order == EnumerationOrderEnum.CreatedAscending);
            Action<NpgsqlCommand> bind = cmd =>
            {
                PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                PostgresqlCommandHelper.Add(cmd, "@conversation_id", conversationId);
                PostgresqlCommandHelper.Add(cmd, "@message_id", messageId);
            };

            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await PostgresqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM conversation_tool_calls" + where + ";", bind, token).ConfigureAwait(false);
                List<ConversationToolCall> rows = await PostgresqlCommandHelper.QueryAsync(conn,
                    "SELECT * FROM conversation_tool_calls" + page.Where(where) + page.Tail + ";",
                    cmd => { bind(cmd); PostgresqlCommandHelper.Bind(cmd, page.Parameters); }, FromReader, token).ConfigureAwait(false);
                return page.Result(rows, total, row => row.CreatedUtc, row => row.Id);
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountByMessagesAsync(string tenantId, string conversationId, List<string> messageIds, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (messageIds == null || messageIds.Count == 0) return counts;

            List<string> distinct = messageIds.Where(m => !String.IsNullOrEmpty(m)).Distinct(StringComparer.Ordinal).ToList();
            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                for (int start = 0; start < distinct.Count; start += 200)
                {
                    List<string> chunk = distinct.Skip(start).Take(200).ToList();
                    List<string> names = new List<string>();
                    for (int i = 0; i < chunk.Count; i++) names.Add("@m" + i);
                    List<ToolCallCountRow> rows = await PostgresqlCommandHelper.QueryAsync(conn,
                        "SELECT message_id, COUNT(*) AS call_count FROM conversation_tool_calls WHERE tenant_id = @tenant_id AND conversation_id = @conversation_id AND message_id IN (" + String.Join(", ", names) + ") GROUP BY message_id;",
                        cmd =>
                        {
                            PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                            PostgresqlCommandHelper.Add(cmd, "@conversation_id", conversationId);
                            for (int i = 0; i < chunk.Count; i++) PostgresqlCommandHelper.Add(cmd, "@m" + i, chunk[i]);
                        },
                        reader => new ToolCallCountRow { MessageId = reader["message_id"]?.ToString() ?? String.Empty, Count = Convert.ToInt32(reader["call_count"]) },
                        token).ConfigureAwait(false);
                    foreach (ToolCallCountRow row in rows) counts[row.MessageId] = row.Count;
                }
            }

            return counts;
        }

        #endregion

        #region Private-Methods

        private static void Bind(NpgsqlCommand cmd, ConversationToolCall call)
        {
            PostgresqlCommandHelper.Add(cmd, "@id", call.Id);
            PostgresqlCommandHelper.Add(cmd, "@tenant_id", call.TenantId);
            PostgresqlCommandHelper.Add(cmd, "@user_id", call.UserId);
            PostgresqlCommandHelper.Add(cmd, "@message_id", call.MessageId);
            PostgresqlCommandHelper.Add(cmd, "@conversation_id", call.ConversationId);
            PostgresqlCommandHelper.Add(cmd, "@call_id", call.CallId);
            PostgresqlCommandHelper.Add(cmd, "@tool_name", call.ToolName);
            PostgresqlCommandHelper.Add(cmd, "@arguments_text", call.ArgumentsText);
            PostgresqlCommandHelper.Add(cmd, "@result_text", call.ResultText);
            PostgresqlCommandHelper.Add(cmd, "@ok", call.Ok);
            PostgresqlCommandHelper.Add(cmd, "@elapsed_ms", call.ElapsedMs);
            PostgresqlCommandHelper.Add(cmd, "@permission_denied", call.PermissionDenied);
            PostgresqlCommandHelper.AddDate(cmd, "@created_utc", call.CreatedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", call.LastUpdateUtc);
        }

        private static ConversationToolCall FromReader(NpgsqlDataReader reader)
        {
            ConversationToolCall call = new ConversationToolCall();
            call.Id = reader["id"].ToString()!;
            call.TenantId = PostgresqlCommandHelper.ReadString(reader["tenant_id"]);
            call.UserId = PostgresqlCommandHelper.ReadString(reader["user_id"]);
            call.MessageId = reader["message_id"].ToString()!;
            call.ConversationId = reader["conversation_id"].ToString()!;
            call.CallId = PostgresqlCommandHelper.ReadString(reader["call_id"]);
            call.ToolName = reader["tool_name"].ToString()!;
            call.ArgumentsText = PostgresqlCommandHelper.ReadString(reader["arguments_text"]);
            call.ResultText = PostgresqlCommandHelper.ReadString(reader["result_text"]);
            call.Ok = PostgresqlCommandHelper.ReadNullableBool(reader["ok"]);
            call.ElapsedMs = PostgresqlCommandHelper.ReadNullableLong(reader["elapsed_ms"]);
            call.PermissionDenied = PostgresqlCommandHelper.ReadNullableBool(reader["permission_denied"]);
            call.CreatedUtc = PostgresqlCommandHelper.ReadDate(reader["created_utc"]);
            call.LastUpdateUtc = PostgresqlCommandHelper.ReadDate(reader["last_update_utc"]);
            return call;
        }

        #endregion
    }
}
