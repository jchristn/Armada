namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The inboxes of employees on either provider. Thread safe.
    /// </summary>
    internal sealed class EmployeeInboxMethods : IEmployeeInboxMethods
    {
        private const string _Columns = "id, tenant_id, employee_id, kind, state, outcome, conversation_id, message_id, sender_user_id, sender_employee_id, lineage_id, tracked_work_id, body, show_thinking, after_sequence, dedupe_key, delivery_count, turn_id, created_utc, delivered_utc, done_utc, last_update_utc, urgency, expires_utc, redeliver_utc, subject_id, forwarded_from_employee_id";
        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeInboxMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task<bool> TryCreateAsync(EmployeeInboxItem item, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            return WriteAsync("INSERT INTO employee_inbox_items (" + _Columns + ") VALUES (@id, @tenant, @employee, @kind, @state, @outcome, @conversation, @message, @sender_user, @sender_employee, @lineage, @work, @body, @thinking, @after, @dedupe, @deliveries, @turn, @created, @delivered, @done, @now, @urgency, @expires, @redeliver, @subject, @forwarded)"
                + " ON CONFLICT (dedupe_key) DO NOTHING;", cmd =>
                {
                    _Sql.Add(cmd, "@id", item.Id);
                    _Sql.Add(cmd, "@tenant", item.TenantId);
                    _Sql.Add(cmd, "@employee", item.EmployeeId);
                    _Sql.Add(cmd, "@kind", item.Kind.ToString());
                    _Sql.Add(cmd, "@state", item.State.ToString());
                    _Sql.Add(cmd, "@outcome", item.Outcome?.ToString());
                    _Sql.Add(cmd, "@conversation", item.ConversationId);
                    _Sql.Add(cmd, "@message", item.MessageId);
                    _Sql.Add(cmd, "@sender_user", item.SenderUserId);
                    _Sql.Add(cmd, "@sender_employee", item.SenderEmployeeId);
                    _Sql.Add(cmd, "@lineage", item.LineageId);
                    _Sql.Add(cmd, "@work", item.TrackedWorkId);
                    _Sql.Add(cmd, "@body", item.Body);
                    _Sql.Add(cmd, "@thinking", item.ShowThinking ? 1 : 0);
                    _Sql.Add(cmd, "@after", item.AfterSequence);
                    _Sql.Add(cmd, "@dedupe", item.DedupeKey);
                    _Sql.Add(cmd, "@deliveries", item.DeliveryCount);
                    _Sql.Add(cmd, "@turn", item.TurnId);
                    _Sql.AddDate(cmd, "@created", item.CreatedUtc);
                    _Sql.AddDate(cmd, "@delivered", item.DeliveredUtc);
                    _Sql.AddDate(cmd, "@done", item.DoneUtc);
                    _Sql.Add(cmd, "@urgency", item.Urgency.ToString());
                    _Sql.AddDate(cmd, "@expires", item.ExpiresUtc);
                    _Sql.AddDate(cmd, "@redeliver", item.RedeliverUtc);
                    _Sql.Add(cmd, "@subject", item.SubjectId);
                    _Sql.Add(cmd, "@forwarded", item.ForwardedFromEmployeeId);
                }, token);
        }

        /// <inheritdoc />
        public async Task<EmployeeInboxItem?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id=@id", cmd => _Sql.Add(cmd, "@id", id), 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<EmployeeInboxItem>> EnumeratePendingAsync(string conversationId, int limit, CancellationToken token = default)
        {
            return QueryAsync("conversation_id=@conversation AND state='Pending'", cmd => _Sql.Add(cmd, "@conversation", conversationId), limit, token);
        }

        /// <inheritdoc />
        public Task<List<EmployeeInboxItem>> EnumerateOpenByEmployeeAsync(string tenantId, string employeeId, int limit, CancellationToken token = default)
        {
            return QueryAsync("tenant_id=@tenant AND employee_id=@employee AND state='Pending'", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@employee", employeeId);
            }, limit, token);
        }

        /// <inheritdoc />
        public Task<List<EmployeeInboxItem>> EnumerateByTurnAsync(string turnId, CancellationToken token = default)
        {
            return QueryAsync("turn_id=@turn", cmd => _Sql.Add(cmd, "@turn", turnId), 1000, token);
        }

        /// <inheritdoc />
        public async Task<EmployeeInboxItem?> ReadByMessageAsync(string conversationId, string messageId, CancellationToken token = default)
        {
            return (await QueryAsync("conversation_id=@conversation AND message_id=@message", cmd =>
            {
                _Sql.Add(cmd, "@conversation", conversationId);
                _Sql.Add(cmd, "@message", messageId);
            }, 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<string>> EnumeratePendingConversationsAsync(int limit, CancellationToken token = default)
        {
            // An item whose redelivery is scheduled waits for its time (AG-5.3): it does not start a turn on its own before then.
            return _Sql.QueryAsync("SELECT conversation_id FROM employee_inbox_items WHERE state='Pending' AND conversation_id IS NOT NULL AND (redeliver_utc IS NULL OR redeliver_utc <= @now) GROUP BY conversation_id ORDER BY MIN(created_utc), conversation_id " + _Sql.Page(0, limit) + ";",
                cmd => _Sql.AddDate(cmd, "@now", DateTime.UtcNow), reader => Convert.ToString(reader[0], CultureInfo.InvariantCulture)!, token);
        }

        /// <inheritdoc />
        public Task<List<EmployeeInboxItem>> EnumerateStrandedAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync("state IN ('Pending','Delivered') AND turn_id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM turns t WHERE t.id=employee_inbox_items.turn_id AND t.state IN ('Queued','Running'))", null, limit, token);
        }

        /// <inheritdoc />
        public Task<bool> TryBindAsync(string id, string turnId, CancellationToken token = default)
        {
            return WriteAsync("UPDATE employee_inbox_items SET turn_id=@turn, last_update_utc=@now WHERE id=@id AND state='Pending' AND turn_id IS NULL;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@turn", turnId);
            }, token);
        }

        /// <inheritdoc />
        public Task<bool> TryDeliverAsync(string id, string turnId, CancellationToken token = default)
        {
            return WriteAsync("UPDATE employee_inbox_items SET state='Delivered', turn_id=@turn, delivery_count=delivery_count+1, delivered_utc=@now, last_update_utc=@now WHERE id=@id AND state='Pending' AND (turn_id IS NULL OR turn_id=@turn);", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@turn", turnId);
            }, token);
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(string id, CancellationToken token = default)
        {
            return WriteAsync("UPDATE employee_inbox_items SET state='Pending', turn_id=NULL, last_update_utc=@now WHERE id=@id AND state IN ('Pending','Delivered');", cmd => _Sql.Add(cmd, "@id", id), token);
        }

        /// <inheritdoc />
        public Task<bool> RequeueAsync(string id, DateTime redeliverUtc, CancellationToken token = default)
        {
            return WriteAsync("UPDATE employee_inbox_items SET state='Pending', turn_id=NULL, redeliver_utc=@at, last_update_utc=@now WHERE id=@id AND state IN ('Pending','Delivered');", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.AddDate(cmd, "@at", redeliverUtc);
            }, token);
        }

        /// <inheritdoc />
        public Task<bool> ClearRedeliveryAsync(string id, CancellationToken token = default)
        {
            return WriteAsync("UPDATE employee_inbox_items SET redeliver_utc=NULL, last_update_utc=@now WHERE id=@id AND state='Pending' AND redeliver_utc IS NOT NULL;", cmd => _Sql.Add(cmd, "@id", id), token);
        }

        /// <inheritdoc />
        public Task<List<EmployeeInboxItem>> EnumerateDueRedeliveriesAsync(DateTime nowUtc, int limit, CancellationToken token = default)
        {
            return QueryAsync("state='Pending' AND redeliver_utc IS NOT NULL AND redeliver_utc <= @at", cmd => _Sql.AddDate(cmd, "@at", nowUtc), limit, token);
        }

        /// <inheritdoc />
        public Task<List<EmployeeInboxItem>> EnumerateExpiredAsync(DateTime nowUtc, int limit, CancellationToken token = default)
        {
            return QueryAsync("state='Pending' AND expires_utc IS NOT NULL AND expires_utc <= @at", cmd => _Sql.AddDate(cmd, "@at", nowUtc), limit, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<EmployeeInboxItem>> EnumerateForEmployeeAsync(string employeeId, EmployeeInboxCriteria criteria, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            ArgumentNullException.ThrowIfNull(criteria);
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string> { "employee_id=@employee" };
            if (criteria.OpenOnly) conditions.Add("state IN ('Pending','Delivered')");
            if (criteria.State.HasValue) conditions.Add("state=@state");
            if (criteria.Kind.HasValue) conditions.Add("kind=@kind");
            if (criteria.Urgency.HasValue) conditions.Add("urgency=@urgency");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = " WHERE " + String.Join(" AND ", conditions);
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@employee", employeeId);
                if (criteria.State.HasValue) _Sql.Add(cmd, "@state", criteria.State.Value.ToString());
                if (criteria.Kind.HasValue) _Sql.Add(cmd, "@kind", criteria.Kind.Value.ToString());
                if (criteria.Urgency.HasValue) _Sql.Add(cmd, "@urgency", criteria.Urgency.Value.ToString());
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM employee_inbox_items" + where + ";", bind, token).ConfigureAwait(false);
            // Urgent first, then oldest first: the order a run reads them in.
            List<EmployeeInboxItem> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM employee_inbox_items" + where
                + " ORDER BY CASE WHEN urgency='Urgent' THEN 0 ELSE 1 END, created_utc, id" + _Sql.Page(query.Offset, query.Limit) + ";", bind, Map, token).ConfigureAwait(false);
            return EnumerationResult<EmployeeInboxItem>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<long> CountOpenAsync(string employeeId, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM employee_inbox_items WHERE employee_id=@employee AND state IN ('Pending','Delivered');", cmd => _Sql.Add(cmd, "@employee", employeeId), token);
        }

        /// <inheritdoc />
        public Task<bool> CompleteAsync(string id, InboxItemOutcomeEnum outcome, CancellationToken token = default)
        {
            return WriteAsync("UPDATE employee_inbox_items SET state='Done', outcome=@outcome, done_utc=@now, last_update_utc=@now WHERE id=@id AND state IN ('Pending','Delivered');", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@outcome", outcome.ToString());
            }, token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteDoneAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                deleted = await _Sql.ExecuteAsync(connection, transaction, "DELETE FROM employee_inbox_items WHERE state='Done' AND done_utc < @before;", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        /// <inheritdoc />
        public Task AddSpeakerAsync(string turnId, string userId, CancellationToken token = default)
        {
            return WriteAsync("INSERT INTO turn_speakers (turn_id, user_id, created_utc) VALUES (@turn, @user, @now) ON CONFLICT (turn_id, user_id) DO NOTHING;", cmd =>
            {
                _Sql.Add(cmd, "@turn", turnId);
                _Sql.Add(cmd, "@user", userId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<string>> EnumerateSpeakersAsync(string turnId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT user_id FROM turn_speakers WHERE turn_id=@turn ORDER BY created_utc, user_id;", cmd => _Sql.Add(cmd, "@turn", turnId), reader => Convert.ToString(reader[0], CultureInfo.InvariantCulture)!, token);
        }

        /// <inheritdoc />
        public Task<List<Proposal>> EnumerateOpenProposalsAsync(string employeeId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT p.id, p.tool_name, p.summary_text, p.user_id, p.created_utc FROM proposals p JOIN conversations c ON c.id=p.conversation_id WHERE c.employee_id=@employee AND p.status='Pending' ORDER BY p.created_utc, p.id " + _Sql.Page(0, limit) + ";",
                cmd => _Sql.Add(cmd, "@employee", employeeId),
                reader => new Proposal
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    ToolName = BlackBoxSqlDialect.ReadString(reader["tool_name"]) ?? String.Empty,
                    SummaryText = BlackBoxSqlDialect.ReadString(reader["summary_text"]) ?? String.Empty,
                    UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
                }, token);
        }

        private Task<List<EmployeeInboxItem>> QueryAsync(string where, Action<DbCommand>? bind, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM employee_inbox_items WHERE " + where + " ORDER BY created_utc, id " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private async Task<bool> WriteAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                changed = await _Sql.ExecuteAsync(connection, transaction, sql, cmd =>
                {
                    bind(cmd);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        private EmployeeInboxItem Map(DbDataReader reader)
        {
            return new EmployeeInboxItem
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], InboxItemKindEnum.Note),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], InboxItemStateEnum.Done),
                Outcome = BlackBoxSqlDialect.ReadNullableEnum<InboxItemOutcomeEnum>(reader["outcome"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                MessageId = BlackBoxSqlDialect.ReadString(reader["message_id"]),
                SenderUserId = BlackBoxSqlDialect.ReadString(reader["sender_user_id"]),
                SenderEmployeeId = BlackBoxSqlDialect.ReadString(reader["sender_employee_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                TrackedWorkId = BlackBoxSqlDialect.ReadString(reader["tracked_work_id"]),
                Body = BlackBoxSqlDialect.ReadString(reader["body"]),
                ShowThinking = BlackBoxSqlDialect.ReadBool(reader["show_thinking"], false),
                AfterSequence = BlackBoxSqlDialect.ReadNullableInt(reader["after_sequence"]),
                DedupeKey = BlackBoxSqlDialect.ReadString(reader["dedupe_key"]),
                DeliveryCount = BlackBoxSqlDialect.ReadNullableInt(reader["delivery_count"]) ?? 0,
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                DeliveredUtc = _Sql.ReadDate(reader["delivered_utc"]),
                DoneUtc = _Sql.ReadDate(reader["done_utc"]),
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue,
                Urgency = BlackBoxSqlDialect.ReadEnum(reader["urgency"], InboxUrgencyEnum.Normal),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                RedeliverUtc = _Sql.ReadDate(reader["redeliver_utc"]),
                SubjectId = BlackBoxSqlDialect.ReadString(reader["subject_id"]),
                ForwardedFromEmployeeId = BlackBoxSqlDialect.ReadString(reader["forwarded_from_employee_id"])
            };
        }
    }
}
