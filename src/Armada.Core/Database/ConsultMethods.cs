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
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Consults on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class ConsultMethods : IConsultMethods
    {
        private const string _Columns = "id, tenant_id, state, asker_employee_id, asker_user_id, asker_conversation_id, asker_turn_id, asker_mission_id, question_text, references_json, parent_consult_id, depth, hop, task_id, turn_id, answer_text, error_text, inbox_item_id, employee_id, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, ticketed_utc, created_utc, started_utc, completed_utc, last_update_utc";
        private const string _Unfinished = "state IN ('Queued', 'Running')";
        private readonly BlackBoxSqlDialect _Sql;

        internal ConsultMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Consult> CreateAsync(Consult consult, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO consults (" + _Columns + ") VALUES (@id, @tenant_id, @state, @asker_employee_id, @asker_user_id, @asker_conversation_id, @asker_turn_id, @asker_mission_id, @question_text, @references_json, @parent_consult_id, @depth, @hop, @task_id, @turn_id, @answer_text, @error_text, @inbox_item_id, @employee_id, @revision_id, @executive_id, @lineage_id, COALESCE(@objective_id, " + AttributionColumns.Objective("@lineage_id") + "), @duty, @trigger_kind, @login_id, @ticketed_utc, @created_utc, @started_utc, @completed_utc, @last_update_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", consult.Id);
                    _Sql.Add(cmd, "@tenant_id", consult.TenantId);
                    _Sql.Add(cmd, "@state", consult.State.ToString());
                    _Sql.Add(cmd, "@asker_employee_id", consult.AskerEmployeeId);
                    _Sql.Add(cmd, "@asker_user_id", consult.AskerUserId);
                    _Sql.Add(cmd, "@asker_conversation_id", consult.AskerConversationId);
                    _Sql.Add(cmd, "@asker_turn_id", consult.AskerTurnId);
                    _Sql.Add(cmd, "@asker_mission_id", consult.AskerMissionId);
                    _Sql.Add(cmd, "@question_text", DeliveredSecrets.Redact(consult.QuestionText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@references_json", DeliveredSecrets.Redact(JsonSerializer.Serialize(consult.References), RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@parent_consult_id", consult.ParentConsultId);
                    _Sql.Add(cmd, "@depth", consult.Depth);
                    _Sql.Add(cmd, "@hop", consult.Hop);
                    _Sql.Add(cmd, "@task_id", consult.TaskId);
                    _Sql.Add(cmd, "@turn_id", consult.TurnId);
                    _Sql.Add(cmd, "@answer_text", DeliveredSecrets.Redact(consult.AnswerText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@error_text", DeliveredSecrets.Redact(consult.ErrorText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@inbox_item_id", consult.InboxItemId);
                    _Sql.Add(cmd, "@employee_id", consult.EmployeeId);
                    _Sql.Add(cmd, "@revision_id", consult.RevisionId);
                    _Sql.Add(cmd, "@executive_id", consult.ExecutiveId);
                    _Sql.Add(cmd, "@lineage_id", consult.LineageId);
                    _Sql.Add(cmd, "@objective_id", consult.ObjectiveId);
                    _Sql.Add(cmd, "@duty", consult.Duty?.ToString());
                    _Sql.Add(cmd, "@trigger_kind", consult.TriggerKind?.ToString());
                    _Sql.Add(cmd, "@login_id", consult.LoginId);
                    _Sql.AddDate(cmd, "@ticketed_utc", consult.TicketedUtc);
                    _Sql.AddDate(cmd, "@created_utc", consult.CreatedUtc);
                    _Sql.AddDate(cmd, "@started_utc", consult.StartedUtc);
                    _Sql.AddDate(cmd, "@completed_utc", consult.CompletedUtc);
                    _Sql.AddDate(cmd, "@last_update_utc", consult.LastUpdateUtc);
                }, token), token).ConfigureAwait(false);
            return consult;
        }

        /// <inheritdoc />
        public async Task<Consult?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Consult?> FindByTurnAsync(string turnId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) return null;
            return (await QueryAsync("turn_id = @turn", cmd => _Sql.Add(cmd, "@turn", turnId), 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Consult>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, ConsultCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictToViewer)
            {
                conditions.Add("(asker_user_id = @viewer_user_id OR lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer_user_id))");
                parameters.Add(new QueryParameter("@viewer_user_id", filter.ViewerUserId));
            }

            Equal(conditions, parameters, "state", criteria?.State?.ToString());
            Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            Equal(conditions, parameters, "parent_consult_id", criteria?.ParentConsultId);
            if (criteria?.EmployeeId != null)
            {
                conditions.Add("(employee_id = @either_employee OR asker_employee_id = @either_employee)");
                parameters.Add(new QueryParameter("@either_employee", criteria.EmployeeId));
            }

            ScopedEnumerationFilter tenant = new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, tenant, false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM consults" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<Consult> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM consults" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            return EnumerationResult<Consult>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<Consult>> EnumerateUnfinishedAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync(_Unfinished, null, limit, token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteFinishedAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM consults WHERE tenant_id = @tenant AND completed_utc < @before AND NOT (" + _Unfinished + ");", cmd =>
                {
                    _Sql.Add(cmd, "@tenant", tenantId);
                    _Sql.AddDate(cmd, "@before", beforeUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAsync(Consult consult, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            consult.LastUpdateUtc = DateTime.UtcNow;
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE consults SET state = @state, task_id = @task, turn_id = @turn, login_id = @login, answer_text = @answer, error_text = @error, started_utc = @started, completed_utc = @completed, last_update_utc = @now WHERE id = @id AND " + _Unfinished + ";", cmd =>
                {
                    _Sql.Add(cmd, "@id", consult.Id);
                    _Sql.Add(cmd, "@state", consult.State.ToString());
                    _Sql.Add(cmd, "@task", consult.TaskId);
                    _Sql.Add(cmd, "@turn", consult.TurnId);
                    _Sql.Add(cmd, "@login", consult.LoginId);
                    _Sql.Add(cmd, "@answer", DeliveredSecrets.Redact(consult.AnswerText, RedactionStreamEnum.Message));
                    _Sql.Add(cmd, "@error", DeliveredSecrets.Redact(consult.ErrorText, RedactionStreamEnum.Message));
                    _Sql.AddDate(cmd, "@started", consult.StartedUtc);
                    _Sql.AddDate(cmd, "@completed", consult.CompletedUtc);
                    _Sql.AddDate(cmd, "@now", consult.LastUpdateUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public Task SetTicketAsync(string id, DateTime? ticketedUtc, string? inboxItemId, CancellationToken token = default)
        {
            return _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                if (ticketedUtc != null) await _Sql.ExecuteAsync(conn, tx, "UPDATE consults SET ticketed_utc = @ticketed WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.AddDate(cmd, "@ticketed", ticketedUtc);
                }, token).ConfigureAwait(false);
                if (inboxItemId != null) await _Sql.ExecuteAsync(conn, tx, "UPDATE consults SET inbox_item_id = @item WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@item", inboxItemId);
                }, token).ConfigureAwait(false);
            }, token);
        }

        /// <inheritdoc />
        public Task<long> CountSinceAsync(string askerEmployeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM consults WHERE asker_employee_id = @employee AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@employee", askerEmployeeId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        private Task<List<Consult>> QueryAsync(string where, Action<DbCommand>? bind, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM consults WHERE " + where + " ORDER BY created_utc, id " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private Consult Map(DbDataReader reader)
        {
            return new Consult
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ConsultStateEnum.Failed),
                AskerEmployeeId = BlackBoxSqlDialect.ReadString(reader["asker_employee_id"]) ?? String.Empty,
                AskerUserId = BlackBoxSqlDialect.ReadString(reader["asker_user_id"]),
                AskerConversationId = BlackBoxSqlDialect.ReadString(reader["asker_conversation_id"]),
                AskerTurnId = BlackBoxSqlDialect.ReadString(reader["asker_turn_id"]),
                AskerMissionId = BlackBoxSqlDialect.ReadString(reader["asker_mission_id"]),
                QuestionText = BlackBoxSqlDialect.ReadString(reader["question_text"]) ?? String.Empty,
                References = JsonSerializer.Deserialize<List<string>>(BlackBoxSqlDialect.ReadString(reader["references_json"]) ?? "[]") ?? new List<string>(),
                ParentConsultId = BlackBoxSqlDialect.ReadString(reader["parent_consult_id"]),
                Depth = BlackBoxSqlDialect.ReadNullableInt(reader["depth"]) ?? 0,
                Hop = BlackBoxSqlDialect.ReadNullableInt(reader["hop"]) ?? 0,
                TaskId = BlackBoxSqlDialect.ReadString(reader["task_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                AnswerText = BlackBoxSqlDialect.ReadString(reader["answer_text"]),
                ErrorText = BlackBoxSqlDialect.ReadString(reader["error_text"]),
                InboxItemId = BlackBoxSqlDialect.ReadString(reader["inbox_item_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]),
                Duty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["duty"]),
                TriggerKind = BlackBoxSqlDialect.ReadNullableEnum<WorkTriggerKindEnum>(reader["trigger_kind"]),
                LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                TicketedUtc = _Sql.ReadDate(reader["ticketed_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                StartedUtc = _Sql.ReadDate(reader["started_utc"]),
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"]),
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
