namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// The questions of conversations on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class ConversationQuestionMethods : IConversationQuestionMethods
    {
        private const string _Columns = "id, tenant_id, user_id, conversation_id, message_id, turn_id, employee_id, state, questions_json, answers_json, answer_message_id, closed_by_user_id, created_utc, closed_utc";
        private const int _MaxTurnSets = 100;
        private const int _BatchSize = 200;
        private readonly BlackBoxSqlDialect _Sql;

        internal ConversationQuestionMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ConversationQuestionSet> CreateAsync(ConversationQuestionSet set, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(set);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO conversation_question_sets (id, tenant_id, user_id, conversation_id, open_conversation_id, message_id, turn_id, employee_id, state, questions_json, answer_filed, created_utc)"
                    + " VALUES (@id, @tenant, @user, @conversation, @conversation, @message, @turn, @employee, 'Open', @questions, 0, @created);", cmd =>
                    {
                        _Sql.Add(cmd, "@id", set.Id);
                        _Sql.Add(cmd, "@tenant", set.TenantId);
                        _Sql.Add(cmd, "@user", set.UserId);
                        _Sql.Add(cmd, "@conversation", set.ConversationId);
                        _Sql.Add(cmd, "@message", set.MessageId);
                        _Sql.Add(cmd, "@turn", set.TurnId);
                        _Sql.Add(cmd, "@employee", set.EmployeeId);
                        _Sql.Add(cmd, "@questions", DeliveredSecrets.Redact(JsonSerializer.Serialize(set.Questions), RedactionStreamEnum.Message));
                        _Sql.AddDate(cmd, "@created", set.CreatedUtc);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return set;
        }

        /// <inheritdoc />
        public async Task<ConversationQuestionSet?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            return (await QueryAsync("tenant_id = @tenant AND id = @id", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, String.Empty, 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ConversationQuestionSet?> ReadOpenAsync(string tenantId, string conversationId, CancellationToken token = default)
        {
            return (await QueryAsync("tenant_id = @tenant AND open_conversation_id = @conversation", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@conversation", conversationId);
            }, String.Empty, 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ConversationQuestionSet?> ReadLatestAsync(string tenantId, string conversationId, CancellationToken token = default)
        {
            return (await QueryAsync("tenant_id = @tenant AND conversation_id = @conversation", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@conversation", conversationId);
            }, " ORDER BY created_utc DESC, id DESC", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<ConversationQuestionAnswer>> ReadKeptAnswersAsync(string tenantId, string id, CancellationToken token = default)
        {
            return (await _Sql.QueryAsync("SELECT answers_json FROM conversation_question_sets WHERE tenant_id = @tenant AND id = @id AND state = 'Open';", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, reader => ReadList<ConversationQuestionAnswer>(reader["answers_json"]), token).ConfigureAwait(false)).FirstOrDefault() ?? new List<ConversationQuestionAnswer>();
        }

        /// <inheritdoc />
        public async Task<bool> TryKeepAnswersAsync(string tenantId, string id, IReadOnlyList<ConversationQuestionAnswer> answers, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(answers);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE conversation_question_sets SET answers_json = @answers WHERE tenant_id = @tenant AND id = @id AND state = 'Open';", cmd =>
                {
                    _Sql.Add(cmd, "@answers", StoredAnswers(answers));
                    _Sql.Add(cmd, "@tenant", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, ConversationQuestionSet>> ReadByMessagesAsync(string tenantId, IReadOnlyList<string> messageIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(messageIds);
            Dictionary<string, ConversationQuestionSet> found = new Dictionary<string, ConversationQuestionSet>(StringComparer.Ordinal);
            foreach (string[] batch in messageIds.Chunk(_BatchSize))
            {
                List<ConversationQuestionSet> sets = await QueryAsync("tenant_id = @tenant AND message_id IN (" + String.Join(", ", batch.Select((id, i) => "@message" + i)) + ")", cmd =>
                {
                    _Sql.Add(cmd, "@tenant", tenantId);
                    for (int i = 0; i < batch.Length; i++) _Sql.Add(cmd, "@message" + i, batch[i]);
                }, String.Empty, batch.Length, token).ConfigureAwait(false);
                foreach (ConversationQuestionSet set in sets) found[set.MessageId] = set;
            }

            return found;
        }

        /// <inheritdoc />
        public Task<List<ConversationQuestionSet>> EnumerateOpenAsync(string? tenantId, string? viewerUserId, int limit, CancellationToken token = default)
        {
            string where = "state = 'Open'";
            if (tenantId != null) where += " AND tenant_id = @tenant";
            if (viewerUserId != null) where += " AND (user_id = @viewer OR conversation_id IN (SELECT id FROM conversations WHERE shared = 1))";
            return QueryAsync(where, cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant", tenantId);
                if (viewerUserId != null) _Sql.Add(cmd, "@viewer", viewerUserId);
            }, " ORDER BY created_utc DESC, id DESC", limit, token);
        }

        /// <inheritdoc />
        public Task<List<ConversationQuestionSet>> EnumerateByTurnAsync(string tenantId, string turnId, CancellationToken token = default)
        {
            return QueryAsync("tenant_id = @tenant AND turn_id = @turn", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@turn", turnId);
            }, " ORDER BY created_utc, id", _MaxTurnSets, token);
        }

        /// <inheritdoc />
        public async Task<bool> TryCloseAsync(ConversationQuestionSet set, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(set);
            if (set.State == ConversationQuestionStateEnum.Open) throw new ArgumentException("A set closes as Answered, Dismissed or Superseded.", nameof(set));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE conversation_question_sets SET state = @state, open_conversation_id = NULL, answers_json = @answers, answer_message_id = @answer_message, closed_by_user_id = @closed_by, closed_utc = @closed"
                    + " WHERE tenant_id = @tenant AND id = @id AND state = 'Open';", cmd =>
                    {
                        _Sql.Add(cmd, "@state", set.State.ToString());
                        _Sql.Add(cmd, "@answers", StoredAnswers(set.Answers));
                        _Sql.Add(cmd, "@answer_message", set.AnswerMessageId);
                        _Sql.Add(cmd, "@closed_by", set.ClosedByUserId);
                        _Sql.AddDate(cmd, "@closed", set.ClosedUtc);
                        _Sql.Add(cmd, "@tenant", set.TenantId);
                        _Sql.Add(cmd, "@id", set.Id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public Task SetReplyAsync(string id, string messageId, string? userId, CancellationToken token = default)
        {
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE conversation_question_sets SET answer_message_id = @message, closed_by_user_id = @user WHERE id = @id AND state = 'Open';", cmd =>
            {
                _Sql.Add(cmd, "@message", messageId);
                _Sql.Add(cmd, "@user", userId);
                _Sql.Add(cmd, "@id", id);
            }, token), token);
        }

        /// <inheritdoc />
        public Task<List<ConversationQuestionSet>> EnumerateRepliedAsync(string? conversationId, int limit, CancellationToken token = default)
        {
            string where = conversationId == null ? "state = 'Open'" : "open_conversation_id = @conversation";
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM conversation_question_sets WHERE " + where
                + " AND EXISTS (SELECT 1 FROM conversation_messages m WHERE m.id = conversation_question_sets.answer_message_id) ORDER BY created_utc, id " + _Sql.Page(0, limit) + ";", cmd =>
                {
                    if (conversationId != null) _Sql.Add(cmd, "@conversation", conversationId);
                }, MapStored, token);
        }

        /// <inheritdoc />
        public Task<List<ConversationQuestionSet>> EnumerateUnfiledAnswersAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync("state = 'Answered' AND answer_filed = 0", null, " ORDER BY closed_utc, id", limit, token);
        }

        /// <inheritdoc />
        public Task MarkAnswerFiledAsync(string id, CancellationToken token = default)
        {
            return WriteOneAsync("UPDATE conversation_question_sets SET answer_filed = 1 WHERE id = @id;", id, token);
        }

        /// <inheritdoc />
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return WriteOneAsync("DELETE FROM conversation_question_sets WHERE id = @id;", id, token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteUnshownAsync(CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM conversation_question_sets WHERE state = 'Open' AND NOT EXISTS (SELECT 1 FROM conversation_messages m WHERE m.id = conversation_question_sets.message_id);", null, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private Task WriteOneAsync(string sql, string id, CancellationToken token)
        {
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, sql, cmd => _Sql.Add(cmd, "@id", id), token), token);
        }

        private Task<List<ConversationQuestionSet>> QueryAsync(string where, Action<DbCommand>? bind, string orderBy, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM conversation_question_sets WHERE " + where + orderBy + " " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private static string? StoredAnswers(IReadOnlyList<ConversationQuestionAnswer> answers)
        {
            return answers.Count == 0 ? null : DeliveredSecrets.Redact(JsonSerializer.Serialize(answers), RedactionStreamEnum.Message);
        }

        private static List<T> ReadList<T>(object? json)
        {
            string? text = BlackBoxSqlDialect.ReadString(json);
            return String.IsNullOrEmpty(text) ? new List<T>() : JsonSerializer.Deserialize<List<T>>(text) ?? new List<T>();
        }

        // An open set shows no answer: a message recorded on it may never have been stored.
        private ConversationQuestionSet Map(DbDataReader reader)
        {
            ConversationQuestionSet set = MapStored(reader);
            if (set.State != ConversationQuestionStateEnum.Open) return set;
            set.AnswerMessageId = null;
            set.ClosedByUserId = null;
            return set;
        }

        // The answers kept on an open set are only in ReadKeptAnswersAsync, so that no close takes them for its own.
        private ConversationQuestionSet MapStored(DbDataReader reader)
        {
            ConversationQuestionSet set = new ConversationQuestionSet
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]) ?? String.Empty,
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]) ?? String.Empty,
                MessageId = BlackBoxSqlDialect.ReadString(reader["message_id"]) ?? String.Empty,
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ConversationQuestionStateEnum.Dismissed),
                Questions = ReadList<ConversationQuestion>(reader["questions_json"]),
                Answers = ReadList<ConversationQuestionAnswer>(reader["answers_json"]),
                AnswerMessageId = BlackBoxSqlDialect.ReadString(reader["answer_message_id"]),
                ClosedByUserId = BlackBoxSqlDialect.ReadString(reader["closed_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                ClosedUtc = _Sql.ReadDate(reader["closed_utc"])
            };
            if (set.State == ConversationQuestionStateEnum.Open) set.Answers = new List<ConversationQuestionAnswer>();
            return set;
        }
    }
}
