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
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Message threads, messages and recipients on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class AgentMessageMethods : IAgentMessageMethods
    {
        private const string _ThreadColumns = "id, tenant_id, subject, state, closed_reason, message_count, created_by_employee_id, created_by_user_id, lineage_id, created_utc, last_message_utc, last_update_utc";
        private const string _MessageColumns = "id, tenant_id, thread_id, sequence, sender_employee_id, sender_user_id, body_text, urgency, hop, employee_id, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc";
        private const string _RecipientColumns = "id, message_id, employee_id, user_id, inbox_item_id, delivered_utc";
        // The inbox item is named before it is stored, so a crash between the two leaves a name without an item.
        private const string _Unfiled = "employee_id IS NOT NULL AND delivered_utc IS NULL AND NOT EXISTS (SELECT 1 FROM employee_inbox_items i WHERE i.id = agent_message_recipients.inbox_item_id)";
        private readonly BlackBoxSqlDialect _Sql;

        internal AgentMessageMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<MessageThread> CreateThreadAsync(MessageThread thread, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(thread);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO message_threads (" + _ThreadColumns + ") VALUES (@id, @tenant_id, @subject, @state, @closed_reason, @message_count, @created_by_employee_id, @created_by_user_id, @lineage_id, @created_utc, @last_message_utc, @last_update_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", thread.Id);
                    _Sql.Add(cmd, "@tenant_id", thread.TenantId);
                    _Sql.Add(cmd, "@subject", DeliveredSecrets.Redact(thread.Subject, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@state", thread.State.ToString());
                    _Sql.Add(cmd, "@closed_reason", DeliveredSecrets.Redact(thread.ClosedReason, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@message_count", thread.MessageCount);
                    _Sql.Add(cmd, "@created_by_employee_id", thread.CreatedByEmployeeId);
                    _Sql.Add(cmd, "@created_by_user_id", thread.CreatedByUserId);
                    _Sql.Add(cmd, "@lineage_id", thread.LineageId);
                    _Sql.AddDate(cmd, "@created_utc", thread.CreatedUtc);
                    _Sql.AddDate(cmd, "@last_message_utc", thread.LastMessageUtc);
                    _Sql.AddDate(cmd, "@last_update_utc", thread.LastUpdateUtc);
                }, token), token).ConfigureAwait(false);
            return thread;
        }

        /// <inheritdoc />
        public async Task<MessageThread?> ReadThreadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT " + _ThreadColumns + " FROM message_threads WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), MapThread, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<bool> CloseThreadAsync(string id, string reason, CancellationToken token = default)
        {
            return MoveThreadAsync(id, "state <> 'Closed'", MessageThreadStateEnum.Closed, reason, token);
        }

        /// <inheritdoc />
        public Task<bool> FreezeThreadAsync(string id, string reason, CancellationToken token = default)
        {
            return MoveThreadAsync(id, "state = 'Open'", MessageThreadStateEnum.Frozen, reason, token);
        }

        /// <inheritdoc />
        public Task<bool> ReleaseThreadAsync(string id, CancellationToken token = default)
        {
            return MoveThreadAsync(id, "state = 'Frozen'", MessageThreadStateEnum.Open, null, token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteQuietAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            const string Quiet = "SELECT t.id FROM message_threads t WHERE t.tenant_id = @tenant AND t.state <> 'Frozen' AND COALESCE(t.last_message_utc, t.created_utc) < @before"
                + " AND NOT EXISTS (SELECT 1 FROM agent_message_recipients r WHERE r.thread_id = t.id AND r.employee_id IS NOT NULL AND r.delivered_utc IS NULL)";
            void Bind(DbCommand cmd)
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.AddDate(cmd, "@before", beforeUtc);
            }

            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                List<string> threads = new List<string>();
                using (DbCommand select = conn.CreateCommand())
                {
                    select.Transaction = tx;
                    select.CommandText = Quiet + ";";
                    Bind(select);
                    using DbDataReader reader = await select.ExecuteReaderAsync(token).ConfigureAwait(false);
                    while (await reader.ReadAsync(token).ConfigureAwait(false)) threads.Add(reader.GetString(0));
                }

                // By id: the test for unread messages reads the rows that the first statement deletes.
                foreach (string thread in threads)
                {
                    await _Sql.ExecuteAsync(conn, tx, "DELETE FROM agent_message_recipients WHERE thread_id = @thread;", cmd => _Sql.Add(cmd, "@thread", thread), token).ConfigureAwait(false);
                    deleted += await _Sql.ExecuteAsync(conn, tx, "DELETE FROM agent_messages WHERE thread_id = @thread;", cmd => _Sql.Add(cmd, "@thread", thread), token).ConfigureAwait(false);
                    await _Sql.ExecuteAsync(conn, tx, "DELETE FROM message_threads WHERE id = @thread;", cmd => _Sql.Add(cmd, "@thread", thread), token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return deleted;
        }

        /// <inheritdoc />
        public async Task<bool> AppendAsync(AgentMessage message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            bool stored = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                // The update locks the thread's row, so two messages never get the same number.
                if (await _Sql.ExecuteAsync(conn, tx, "UPDATE message_threads SET message_count = message_count + 1, last_message_utc = @now, last_update_utc = @now WHERE id = @id AND state = 'Open';", cmd =>
                {
                    _Sql.Add(cmd, "@id", message.MessageThreadId);
                    _Sql.AddDate(cmd, "@now", message.CreatedUtc);
                }, token).ConfigureAwait(false) == 0) return;
                message.Sequence = (int)await _Sql.ScalarLongAsync(conn, tx, "SELECT message_count FROM message_threads WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", message.MessageThreadId), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO agent_messages (" + _MessageColumns + ") VALUES (@id, @tenant_id, @thread_id, @sequence, @sender_employee_id, @sender_user_id, @body_text, @urgency, @hop, @employee_id, @revision_id, @executive_id, @lineage_id, COALESCE(@objective_id, " + AttributionColumns.Objective("@lineage_id") + "), @duty, @trigger_kind, @login_id, @created_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", message.Id);
                    _Sql.Add(cmd, "@tenant_id", message.TenantId);
                    _Sql.Add(cmd, "@thread_id", message.MessageThreadId);
                    _Sql.Add(cmd, "@sequence", message.Sequence);
                    _Sql.Add(cmd, "@sender_employee_id", message.SenderEmployeeId);
                    _Sql.Add(cmd, "@sender_user_id", message.SenderUserId);
                    _Sql.Add(cmd, "@body_text", DeliveredSecrets.Redact(message.BodyText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@urgency", message.Urgency.ToString());
                    _Sql.Add(cmd, "@hop", message.Hop);
                    _Sql.Add(cmd, "@employee_id", message.EmployeeId);
                    _Sql.Add(cmd, "@revision_id", message.RevisionId);
                    _Sql.Add(cmd, "@executive_id", message.ExecutiveId);
                    _Sql.Add(cmd, "@lineage_id", message.LineageId);
                    _Sql.Add(cmd, "@objective_id", message.ObjectiveId);
                    _Sql.Add(cmd, "@duty", message.Duty?.ToString());
                    _Sql.Add(cmd, "@trigger_kind", message.TriggerKind?.ToString());
                    _Sql.Add(cmd, "@login_id", message.LoginId);
                    _Sql.AddDate(cmd, "@created_utc", message.CreatedUtc);
                }, token).ConfigureAwait(false);
                foreach (AgentMessageRecipient recipient in message.Recipients)
                {
                    recipient.MessageId = message.Id;
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO agent_message_recipients (" + _RecipientColumns + ", thread_id, created_utc) VALUES (@id, @message_id, @employee_id, @user_id, @inbox_item_id, @delivered_utc, @thread_id, @created_utc);", cmd =>
                    {
                        _Sql.Add(cmd, "@id", recipient.Id);
                        _Sql.Add(cmd, "@message_id", recipient.MessageId);
                        _Sql.Add(cmd, "@employee_id", recipient.EmployeeId);
                        _Sql.Add(cmd, "@user_id", recipient.UserId);
                        _Sql.Add(cmd, "@inbox_item_id", recipient.InboxItemId);
                        _Sql.AddDate(cmd, "@delivered_utc", recipient.DeliveredUtc);
                        _Sql.Add(cmd, "@thread_id", message.MessageThreadId);
                        _Sql.AddDate(cmd, "@created_utc", message.CreatedUtc);
                    }, token).ConfigureAwait(false);
                }

                stored = true;
            }, token).ConfigureAwait(false);
            return stored;
        }

        /// <inheritdoc />
        public async Task<AgentMessage?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await MessagesAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), "created_utc", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<MessageThread>> EnumerateThreadsAsync(EnumerationQuery query, ScopedEnumerationFilter filter, MessageThreadCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictToViewer)
            {
                conditions.Add("(created_by_user_id = @viewer_user_id OR id IN (SELECT thread_id FROM agent_messages WHERE sender_user_id = @viewer_user_id) OR id IN (SELECT thread_id FROM agent_message_recipients WHERE user_id = @viewer_user_id) OR lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer_user_id))");
                parameters.Add(new QueryParameter("@viewer_user_id", filter.ViewerUserId));
            }

            Equal(conditions, parameters, "state", criteria?.State?.ToString());
            Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            if (criteria?.EmployeeId != null)
            {
                conditions.Add("(id IN (SELECT thread_id FROM agent_messages WHERE sender_employee_id = @either_employee) OR id IN (SELECT thread_id FROM agent_message_recipients WHERE employee_id = @either_employee))");
                parameters.Add(new QueryParameter("@either_employee", criteria.EmployeeId));
            }

            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, Tenant(filter), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM message_threads" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<MessageThread> page = await _Sql.QueryAsync("SELECT " + _ThreadColumns + " FROM message_threads" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), MapThread, token).ConfigureAwait(false);
            return EnumerationResult<MessageThread>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<AgentMessage>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, AgentMessageCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictToViewer)
            {
                conditions.Add("(sender_user_id = @viewer_user_id OR id IN (SELECT message_id FROM agent_message_recipients WHERE user_id = @viewer_user_id) OR lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer_user_id))");
                parameters.Add(new QueryParameter("@viewer_user_id", filter.ViewerUserId));
            }

            Equal(conditions, parameters, "thread_id", criteria?.MessageThreadId);
            Equal(conditions, parameters, "urgency", criteria?.Urgency?.ToString());
            Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            if (criteria?.EmployeeId != null)
            {
                conditions.Add("(sender_employee_id = @either_employee OR id IN (SELECT message_id FROM agent_message_recipients WHERE employee_id = @either_employee))");
                parameters.Add(new QueryParameter("@either_employee", criteria.EmployeeId));
            }

            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, Tenant(filter), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM agent_messages" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<AgentMessage> page = await _Sql.QueryAsync("SELECT " + _MessageColumns + " FROM agent_messages" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            await FillAsync(page, token).ConfigureAwait(false);
            return EnumerationResult<AgentMessage>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<List<AgentMessage>> EnumerateLatestAsync(string threadId, int limit, CancellationToken token = default)
        {
            List<AgentMessage> messages = await MessagesAsync("thread_id = @thread", cmd => _Sql.Add(cmd, "@thread", threadId), "sequence DESC", limit, token).ConfigureAwait(false);
            messages.Reverse();
            return messages;
        }

        /// <inheritdoc />
        public Task<List<AgentMessageRecipient>> EnumerateParticipantsAsync(string threadId, CancellationToken token = default)
        {
            // A sender is an employee, or the person when no employee sent it: the person an employee runs for takes no part by that.
            return _Sql.QueryAsync("SELECT sender_employee_id AS employee_id, CASE WHEN sender_employee_id IS NULL THEN sender_user_id ELSE NULL END AS user_id FROM agent_messages WHERE thread_id = @thread"
                + " UNION SELECT employee_id, user_id FROM agent_message_recipients WHERE thread_id = @thread;", cmd => _Sql.Add(cmd, "@thread", threadId),
                reader => new AgentMessageRecipient { EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]), UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]) }, token);
        }

        /// <inheritdoc />
        public Task SetInboxItemAsync(string recipientId, string inboxItemId, CancellationToken token = default)
        {
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE agent_message_recipients SET inbox_item_id = @item WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", recipientId);
                _Sql.Add(cmd, "@item", inboxItemId);
            }, token), token);
        }

        /// <inheritdoc />
        public async Task<List<AgentMessage>> MarkDeliveredAsync(string turnId, CancellationToken token = default)
        {
            List<AgentMessage> delivered = new List<AgentMessage>();
            if (String.IsNullOrEmpty(turnId)) return delivered;
            List<AgentMessageRecipient> taken = await _Sql.QueryAsync("SELECT " + _RecipientColumns + " FROM agent_message_recipients WHERE delivered_utc IS NULL AND inbox_item_id IN (SELECT id FROM employee_inbox_items WHERE turn_id = @turn);",
                cmd => _Sql.Add(cmd, "@turn", turnId), MapRecipient, token).ConfigureAwait(false);
            foreach (AgentMessageRecipient recipient in taken)
            {
                int changed = 0;
                DateTime now = DateTime.UtcNow;
                await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
                {
                    changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE agent_message_recipients SET delivered_utc = COALESCE((SELECT delivered_utc FROM employee_inbox_items WHERE id = @item), @now) WHERE id = @id AND delivered_utc IS NULL;", cmd =>
                    {
                        _Sql.Add(cmd, "@id", recipient.Id);
                        _Sql.Add(cmd, "@item", recipient.InboxItemId);
                        _Sql.AddDate(cmd, "@now", now);
                    }, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
                AgentMessage? message = changed == 0 ? null : await ReadAsync(recipient.MessageId, token).ConfigureAwait(false);
                if (message == null) continue;
                message.Recipients.RemoveAll(r => r.Id != recipient.Id);
                delivered.Add(message);
            }

            return delivered;
        }

        /// <inheritdoc />
        public async Task<List<AgentMessage>> EnumerateUnfiledAsync(int limit, CancellationToken token = default)
        {
            List<AgentMessage> messages = await MessagesAsync("id IN (SELECT message_id FROM agent_message_recipients WHERE " + _Unfiled + ")", null, "created_utc", limit, token).ConfigureAwait(false);
            List<string> unfiled = await _Sql.QueryAsync("SELECT id FROM agent_message_recipients WHERE " + _Unfiled + ";", null, reader => BlackBoxSqlDialect.ReadString(reader["id"])!, token).ConfigureAwait(false);
            foreach (AgentMessage message in messages) message.Recipients.RemoveAll(r => !unfiled.Contains(r.Id));
            return messages;
        }

        /// <inheritdoc />
        public Task<long> CountSinceAsync(string senderEmployeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM agent_messages WHERE sender_employee_id = @employee AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@employee", senderEmployeeId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        /// <inheritdoc />
        public async Task<bool> HasWorkInLineageAsync(string lineageId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId) || String.IsNullOrEmpty(employeeId)) return false;
            return await _Sql.ScalarLongAsync("SELECT (SELECT COUNT(*) FROM missions WHERE lineage_id = @lineage AND employee_id = @employee) + (SELECT COUNT(*) FROM turns WHERE lineage_id = @lineage AND employee_id = @employee)"
                + " + (SELECT COUNT(*) FROM agent_tasks WHERE lineage_id = @lineage AND (employee_id = @employee OR caller_employee_id = @employee));", cmd =>
            {
                _Sql.Add(cmd, "@lineage", lineageId);
                _Sql.Add(cmd, "@employee", employeeId);
            }, token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public async Task<int> ReadHighestHopAsync(string turnId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) return 0;
            return (int)await _Sql.ScalarLongAsync("SELECT COALESCE(MAX(hop), 0) FROM (SELECT m.hop AS hop FROM employee_inbox_items i JOIN agent_message_recipients r ON r.inbox_item_id = i.id JOIN agent_messages m ON m.id = r.message_id WHERE i.turn_id = @turn"
                + " UNION ALL SELECT c.hop AS hop FROM employee_inbox_items i JOIN consults c ON c.inbox_item_id = i.id WHERE i.turn_id = @turn) taken;", cmd => _Sql.Add(cmd, "@turn", turnId), token).ConfigureAwait(false);
        }

        private async Task<List<AgentMessage>> MessagesAsync(string where, Action<DbCommand>? bind, string orderBy, int limit, CancellationToken token)
        {
            List<AgentMessage> messages = await _Sql.QueryAsync("SELECT " + _MessageColumns + " FROM agent_messages WHERE " + where + " ORDER BY " + orderBy + ", id " + _Sql.Page(0, limit) + ";", bind, Map, token).ConfigureAwait(false);
            await FillAsync(messages, token).ConfigureAwait(false);
            return messages;
        }

        private async Task FillAsync(List<AgentMessage> messages, CancellationToken token)
        {
            if (messages.Count == 0) return;
            List<string> names = messages.Select((m, i) => "@m" + i).ToList();
            List<AgentMessageRecipient> recipients = await _Sql.QueryAsync("SELECT " + _RecipientColumns + " FROM agent_message_recipients WHERE message_id IN (" + String.Join(", ", names) + ") ORDER BY id;", cmd =>
            {
                for (int i = 0; i < messages.Count; i++) _Sql.Add(cmd, names[i], messages[i].Id);
            }, MapRecipient, token).ConfigureAwait(false);
            foreach (AgentMessage message in messages) message.Recipients = recipients.Where(r => r.MessageId == message.Id).ToList();
        }

        private static ScopedEnumerationFilter Tenant(ScopedEnumerationFilter filter)
        {
            return new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private MessageThread MapThread(DbDataReader reader)
        {
            return new MessageThread
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Subject = BlackBoxSqlDialect.ReadString(reader["subject"]) ?? String.Empty,
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], MessageThreadStateEnum.Closed),
                ClosedReason = BlackBoxSqlDialect.ReadString(reader["closed_reason"]),
                MessageCount = BlackBoxSqlDialect.ReadNullableInt(reader["message_count"]) ?? 0,
                CreatedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["created_by_employee_id"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastMessageUtc = _Sql.ReadDate(reader["last_message_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }

        private AgentMessage Map(DbDataReader reader)
        {
            return new AgentMessage
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                MessageThreadId = BlackBoxSqlDialect.ReadString(reader["thread_id"]) ?? String.Empty,
                Sequence = BlackBoxSqlDialect.ReadNullableInt(reader["sequence"]) ?? 0,
                SenderEmployeeId = BlackBoxSqlDialect.ReadString(reader["sender_employee_id"]),
                SenderUserId = BlackBoxSqlDialect.ReadString(reader["sender_user_id"]),
                BodyText = BlackBoxSqlDialect.ReadString(reader["body_text"]) ?? String.Empty,
                Urgency = BlackBoxSqlDialect.ReadEnum(reader["urgency"], InboxUrgencyEnum.Normal),
                Hop = BlackBoxSqlDialect.ReadNullableInt(reader["hop"]) ?? 0,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]),
                Duty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["duty"]),
                TriggerKind = BlackBoxSqlDialect.ReadNullableEnum<WorkTriggerKindEnum>(reader["trigger_kind"]),
                LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
            };
        }

        private AgentMessageRecipient MapRecipient(DbDataReader reader)
        {
            return new AgentMessageRecipient
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty,
                MessageId = BlackBoxSqlDialect.ReadString(reader["message_id"]) ?? String.Empty,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                InboxItemId = BlackBoxSqlDialect.ReadString(reader["inbox_item_id"]),
                DeliveredUtc = _Sql.ReadDate(reader["delivered_utc"])
            };
        }

        private async Task<bool> MoveThreadAsync(string id, string from, MessageThreadStateEnum to, string? reason, CancellationToken token)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE message_threads SET state = @state, closed_reason = @reason, last_update_utc = @now WHERE id = @id AND " + from + ";", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@state", to.ToString());
                    _Sql.Add(cmd, "@reason", DeliveredSecrets.Redact(reason, RedactionStreamEnum.Message));
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }
    }
}
