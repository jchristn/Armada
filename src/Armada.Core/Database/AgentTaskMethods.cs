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
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Agent tasks on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class AgentTaskMethods : IAgentTaskMethods
    {
        private const string _Columns = "id, tenant_id, kind, state, caller_kind, caller_employee_id, caller_user_id, caller_conversation_id, context_id, title, instructions, vessel_id, voyage_id, mission_id, conversation_id, inbox_item_id, turn_id, parent_task_id, hop, depth, result_text, error_text, request_key, employee_id, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc, last_update_utc, completed_utc, fan_out_id";
        private static readonly string _Unfinished = "state IN (" + String.Join(", ", Enum.GetValues<AgentTaskStateEnum>().Where(s => !AgentTaskStates.IsFinal(s)).Select(s => "'" + s + "'")) + ")";
        private readonly BlackBoxSqlDialect _Sql;

        internal AgentTaskMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<AgentTask> CreateAsync(AgentTask task, string? text, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO agent_tasks (" + _Columns + ") VALUES (@id, @tenant, @kind, @state, @caller_kind, @caller_employee, @caller_user, @caller_conversation, @context, @title, @instructions, @vessel, @voyage, @mission, @conversation, @inbox, @turn, @parent, @hop, @depth, @result, @error, @request_key, @employee, @revision, @executive, @lineage, COALESCE(@objective, " + AttributionColumns.Objective("@lineage") + "), @duty, @trigger, @login, @created, @updated, @completed, @fan_out);", cmd =>
                {
                    _Sql.Add(cmd, "@id", task.Id);
                    _Sql.Add(cmd, "@tenant", task.TenantId);
                    _Sql.Add(cmd, "@kind", task.Kind.ToString());
                    _Sql.Add(cmd, "@state", task.State.ToString());
                    _Sql.Add(cmd, "@caller_kind", task.CallerKind.ToString());
                    _Sql.Add(cmd, "@caller_employee", task.CallerEmployeeId);
                    _Sql.Add(cmd, "@caller_user", task.CallerUserId);
                    _Sql.Add(cmd, "@caller_conversation", task.CallerConversationId);
                    _Sql.Add(cmd, "@context", task.ContextId);
                    _Sql.Add(cmd, "@title", DeliveredSecrets.Redact(task.Title, RedactionStreamEnum.A2A));
                    _Sql.Add(cmd, "@instructions", DeliveredSecrets.Redact(task.Instructions, RedactionStreamEnum.A2A));
                    _Sql.Add(cmd, "@vessel", task.VesselId);
                    _Sql.Add(cmd, "@voyage", task.VoyageId);
                    _Sql.Add(cmd, "@mission", task.MissionId);
                    _Sql.Add(cmd, "@conversation", task.ConversationId);
                    _Sql.Add(cmd, "@inbox", task.InboxItemId);
                    _Sql.Add(cmd, "@turn", task.TurnId);
                    _Sql.Add(cmd, "@parent", task.ParentTaskId);
                    _Sql.Add(cmd, "@hop", task.Hop);
                    _Sql.Add(cmd, "@depth", task.Depth);
                    _Sql.Add(cmd, "@result", DeliveredSecrets.Redact(task.ResultText, RedactionStreamEnum.A2A));
                    _Sql.Add(cmd, "@error", DeliveredSecrets.Redact(task.ErrorText, RedactionStreamEnum.A2A));
                    _Sql.Add(cmd, "@request_key", task.RequestKey);
                    _Sql.Add(cmd, "@employee", task.EmployeeId);
                    _Sql.Add(cmd, "@revision", task.RevisionId);
                    _Sql.Add(cmd, "@executive", task.ExecutiveId);
                    _Sql.Add(cmd, "@lineage", task.LineageId);
                    _Sql.Add(cmd, "@objective", task.ObjectiveId);
                    _Sql.Add(cmd, "@duty", task.Duty?.ToString());
                    _Sql.Add(cmd, "@trigger", task.TriggerKind?.ToString());
                    _Sql.Add(cmd, "@login", task.LoginId);
                    _Sql.AddDate(cmd, "@created", task.CreatedUtc);
                    _Sql.AddDate(cmd, "@updated", task.LastUpdateUtc);
                    _Sql.AddDate(cmd, "@completed", task.CompletedUtc);
                    _Sql.Add(cmd, "@fan_out", task.FanOutId);
                }, token).ConfigureAwait(false);
                await InsertEventAsync(conn, tx, task, text, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return task;
        }

        /// <inheritdoc />
        public async Task<AgentTask?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), "", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<AgentTask>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, AgentTaskCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictToViewer)
            {
                conditions.Add("(caller_user_id = @viewer_user_id OR lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer_user_id))");
                parameters.Add(new QueryParameter("@viewer_user_id", filter.ViewerUserId));
            }

            Equal(conditions, parameters, "state", criteria?.State?.ToString());
            Equal(conditions, parameters, "kind", criteria?.Kind?.ToString());
            Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            Equal(conditions, parameters, "voyage_id", criteria?.VoyageId);
            Equal(conditions, parameters, "mission_id", criteria?.MissionId);
            Equal(conditions, parameters, "objective_id", criteria?.ObjectiveId);
            if (criteria?.EmployeeId != null)
            {
                conditions.Add("(employee_id = @either_employee OR caller_employee_id = @either_employee)");
                parameters.Add(new QueryParameter("@either_employee", criteria.EmployeeId));
            }

            ScopedEnumerationFilter tenant = new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, tenant, false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM agent_tasks" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<AgentTask> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM agent_tasks" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            return EnumerationResult<AgentTask>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<AgentTask>> EnumerateUnfinishedAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync(_Unfinished, null, " ORDER BY created_utc, id", limit, token);
        }

        /// <inheritdoc />
        public Task<List<AgentTask>> EnumerateUnfinishedForWorkAsync(string? voyageId, string? missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId) && String.IsNullOrEmpty(missionId)) return Task.FromResult(new List<AgentTask>());
            return QueryAsync(_Unfinished + " AND (voyage_id = @voyage OR mission_id = @mission)", cmd =>
            {
                _Sql.Add(cmd, "@voyage", voyageId ?? String.Empty);
                _Sql.Add(cmd, "@mission", missionId ?? String.Empty);
            }, " ORDER BY created_utc, id", 100, token);
        }

        /// <inheritdoc />
        public async Task<List<AgentTask>> EnumerateByInboxItemsAsync(List<string> inboxItemIds, CancellationToken token = default)
        {
            List<AgentTask> found = new List<AgentTask>();
            if (inboxItemIds == null) return found;
            foreach (string id in inboxItemIds.Where(i => !String.IsNullOrEmpty(i)).Distinct(StringComparer.Ordinal))
                found.AddRange(await QueryAsync("inbox_item_id = @item", cmd => _Sql.Add(cmd, "@item", id), "", 10, token).ConfigureAwait(false));
            return found;
        }

        /// <inheritdoc />
        public Task<List<AgentTask>> EnumerateByFanOutAsync(string fanOutId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(fanOutId)) return Task.FromResult(new List<AgentTask>());
            return QueryAsync("fan_out_id = @fan_out", cmd => _Sql.Add(cmd, "@fan_out", fanOutId), " ORDER BY created_utc, id", 100, token);
        }

        /// <inheritdoc />
        public Task<List<AgentTask>> EnumerateUnfinishedInConversationAsync(string? conversationId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(conversationId)) return Task.FromResult(new List<AgentTask>());
            return QueryAsync(_Unfinished + " AND conversation_id = @conversation", cmd => _Sql.Add(cmd, "@conversation", conversationId), " ORDER BY created_utc, id", 100, token);
        }

        /// <inheritdoc />
        public async Task<AgentTask?> FindWorkingOnAsync(string employeeId, string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId) || String.IsNullOrEmpty(lineageId)) return null;
            return (await QueryAsync(_Unfinished + " AND kind <> 'Consult' AND employee_id = @employee AND lineage_id = @lineage", cmd =>
            {
                _Sql.Add(cmd, "@employee", employeeId);
                _Sql.Add(cmd, "@lineage", lineageId);
            }, " ORDER BY created_utc DESC, id DESC", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task UpdateLinksAsync(AgentTask task, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            task.LastUpdateUtc = DateTime.UtcNow;
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE agent_tasks SET voyage_id = @voyage, mission_id = @mission, conversation_id = @conversation, inbox_item_id = @inbox, turn_id = @turn, last_update_utc = @now WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", task.Id);
                    _Sql.Add(cmd, "@voyage", task.VoyageId);
                    _Sql.Add(cmd, "@mission", task.MissionId);
                    _Sql.Add(cmd, "@conversation", task.ConversationId);
                    _Sql.Add(cmd, "@inbox", task.InboxItemId);
                    _Sql.Add(cmd, "@turn", task.TurnId);
                    _Sql.AddDate(cmd, "@now", task.LastUpdateUtc);
                }, token), token);
        }

        /// <inheritdoc />
        public async Task<bool> TransitionAsync(AgentTask task, string? text, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            task.LastUpdateUtc = DateTime.UtcNow;
            if (AgentTaskStates.IsFinal(task.State) && task.CompletedUtc == null) task.CompletedUtc = task.LastUpdateUtc;
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE agent_tasks SET state = @state, result_text = @result, error_text = @error, turn_id = @turn, completed_utc = @completed, last_update_utc = @now WHERE id = @id AND " + _Unfinished + ";", cmd =>
                {
                    _Sql.Add(cmd, "@id", task.Id);
                    _Sql.Add(cmd, "@state", task.State.ToString());
                    _Sql.Add(cmd, "@result", DeliveredSecrets.Redact(task.ResultText, RedactionStreamEnum.A2A));
                    _Sql.Add(cmd, "@error", DeliveredSecrets.Redact(task.ErrorText, RedactionStreamEnum.A2A));
                    _Sql.Add(cmd, "@turn", task.TurnId);
                    _Sql.AddDate(cmd, "@completed", task.CompletedUtc);
                    _Sql.AddDate(cmd, "@now", task.LastUpdateUtc);
                }, token).ConfigureAwait(false);
                if (changed == 1) await InsertEventAsync(conn, tx, task, text, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public Task<List<AgentTaskEvent>> EnumerateEventsAsync(string taskId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT id, task_id, tenant_id, sequence, state, text, turn_id, created_utc, kind, payload FROM agent_task_events WHERE task_id = @task ORDER BY sequence " + _Sql.Page(0, limit) + ";",
                cmd => _Sql.Add(cmd, "@task", taskId), reader => new AgentTaskEvent
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    TaskId = BlackBoxSqlDialect.ReadString(reader["task_id"]) ?? String.Empty,
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                    Sequence = BlackBoxSqlDialect.ReadNullableInt(reader["sequence"]) ?? 0,
                    State = BlackBoxSqlDialect.ReadEnum(reader["state"], AgentTaskStateEnum.Submitted),
                    Text = BlackBoxSqlDialect.ReadString(reader["text"]),
                    TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                    Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], AgentTaskEventKindEnum.State),
                    Payload = BlackBoxSqlDialect.ReadString(reader["payload"])
                }, token);
        }

        /// <inheritdoc />
        public async Task<string?> ReadThreadAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) return null;
            List<string> rows = await _Sql.QueryAsync("SELECT conversation_id FROM management_threads WHERE employee_id = @employee;", cmd => _Sql.Add(cmd, "@employee", employeeId),
                reader => Convert.ToString(reader[0], CultureInfo.InvariantCulture)!, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public Task SetThreadAsync(string employeeId, string? tenantId, string conversationId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (String.IsNullOrEmpty(conversationId)) throw new ArgumentNullException(nameof(conversationId));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO management_threads (employee_id, tenant_id, conversation_id, created_utc) VALUES (@employee, @tenant, @conversation, @now) ON CONFLICT (employee_id) DO UPDATE SET conversation_id = excluded.conversation_id;", cmd =>
                {
                    _Sql.Add(cmd, "@employee", employeeId);
                    _Sql.Add(cmd, "@tenant", tenantId);
                    _Sql.Add(cmd, "@conversation", conversationId);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                }, token), token);
        }

        private async Task InsertEventAsync(DbConnection conn, DbTransaction tx, AgentTask task, string? text, CancellationToken token)
        {
            long next = await _Sql.ScalarLongAsync(conn, tx, "SELECT COALESCE(MAX(sequence), 0) + 1 FROM agent_task_events WHERE task_id = @task;", cmd => _Sql.Add(cmd, "@task", task.Id), token).ConfigureAwait(false);
            AgentTaskEvent entry = new AgentTaskEvent { TaskId = task.Id, TenantId = task.TenantId, Sequence = (int)next, State = task.State, Text = text, TurnId = task.TurnId, CreatedUtc = task.LastUpdateUtc };
            await _Sql.ExecuteAsync(conn, tx, "INSERT INTO agent_task_events (id, task_id, tenant_id, sequence, state, text, turn_id, created_utc) VALUES (@id, @task, @tenant, @sequence, @state, @text, @turn, @created);", cmd =>
            {
                _Sql.Add(cmd, "@id", entry.Id);
                _Sql.Add(cmd, "@task", entry.TaskId);
                _Sql.Add(cmd, "@tenant", entry.TenantId);
                _Sql.Add(cmd, "@sequence", entry.Sequence);
                _Sql.Add(cmd, "@state", entry.State.ToString());
                _Sql.Add(cmd, "@text", DeliveredSecrets.Redact(entry.Text, RedactionStreamEnum.A2A));
                _Sql.Add(cmd, "@turn", entry.TurnId);
                _Sql.AddDate(cmd, "@created", entry.CreatedUtc);
            }, token).ConfigureAwait(false);
        }

        private Task<List<AgentTask>> QueryAsync(string where, Action<DbCommand>? bind, string orderBy, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM agent_tasks WHERE " + where + orderBy + " " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private AgentTask Map(DbDataReader reader)
        {
            string? duty = BlackBoxSqlDialect.ReadString(reader["duty"]);
            string? trigger = BlackBoxSqlDialect.ReadString(reader["trigger_kind"]);
            return new AgentTask
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], AgentTaskKindEnum.Question),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], AgentTaskStateEnum.Failed),
                CallerKind = BlackBoxSqlDialect.ReadEnum(reader["caller_kind"], AgentTaskCallerKindEnum.Employee),
                CallerEmployeeId = BlackBoxSqlDialect.ReadString(reader["caller_employee_id"]),
                CallerUserId = BlackBoxSqlDialect.ReadString(reader["caller_user_id"]),
                CallerConversationId = BlackBoxSqlDialect.ReadString(reader["caller_conversation_id"]),
                ContextId = BlackBoxSqlDialect.ReadString(reader["context_id"]),
                Title = BlackBoxSqlDialect.ReadString(reader["title"]) ?? String.Empty,
                Instructions = BlackBoxSqlDialect.ReadString(reader["instructions"]),
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                InboxItemId = BlackBoxSqlDialect.ReadString(reader["inbox_item_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                ParentTaskId = BlackBoxSqlDialect.ReadString(reader["parent_task_id"]),
                Hop = BlackBoxSqlDialect.ReadNullableInt(reader["hop"]) ?? 0,
                Depth = BlackBoxSqlDialect.ReadNullableInt(reader["depth"]) ?? 1,
                ResultText = BlackBoxSqlDialect.ReadString(reader["result_text"]),
                ErrorText = BlackBoxSqlDialect.ReadString(reader["error_text"]),
                RequestKey = BlackBoxSqlDialect.ReadString(reader["request_key"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]),
                Duty = duty != null && Enum.TryParse(duty, out DutyEnum parsedDuty) ? parsedDuty : null,
                TriggerKind = trigger != null && Enum.TryParse(trigger, out WorkTriggerKindEnum parsedTrigger) ? parsedTrigger : null,
                LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"]),
                FanOutId = BlackBoxSqlDialect.ReadString(reader["fan_out_id"])
            };
        }
    }
}
