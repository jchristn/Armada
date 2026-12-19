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
    /// Escalations on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class EscalationMethods : IEscalationMethods
    {
        private const string _Columns = "id, tenant_id, state, question, context_text, options_json, recommendation, severity, blocking, language, level, holder_employee_id, held_since_utc, mission_id, voyage_id, conversation_id, turn_id, user_id, question_key, answer_option, answer_text, answered_by_employee_id, answered_by_user_id, answered_utc, employee_id, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal EscalationMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Escalation?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), "", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Escalation>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, EscalationCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictToViewer)
            {
                conditions.Add("(user_id = @viewer OR lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer) OR executive_id IN (SELECT id FROM employees WHERE owner_user_id = @viewer)"
                    + " OR executive_id IN (SELECT employee_id FROM office_members WHERE user_id = @viewer" + (criteria?.AnswerableOnly == true ? " AND can_approve = 1" : "") + "))");
                parameters.Add(new QueryParameter("@viewer", filter.ViewerUserId));
            }

            Equal(conditions, parameters, "state", criteria?.State?.ToString());
            Equal(conditions, parameters, "level", criteria?.Level?.ToString());
            Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            Equal(conditions, parameters, "voyage_id", criteria?.VoyageId);
            Equal(conditions, parameters, "mission_id", criteria?.MissionId);
            if (criteria?.EmployeeId != null)
            {
                conditions.Add("(employee_id = @either OR holder_employee_id = @either OR answered_by_employee_id = @either)");
                parameters.Add(new QueryParameter("@either", criteria.EmployeeId));
            }

            if (criteria?.ReaderEmployeeId != null)
            {
                conditions.Add("(employee_id = @reader OR holder_employee_id = @reader OR answered_by_employee_id = @reader)");
                parameters.Add(new QueryParameter("@reader", criteria.ReaderEmployeeId));
            }

            if (criteria?.ExcludeIds != null && criteria.ExcludeIds.Count > 0)
            {
                List<string> excluded = criteria.ExcludeIds.ToList();
                conditions.Add("id NOT IN (" + String.Join(", ", excluded.Select((id, i) => "@excluded" + i)) + ")");
                for (int i = 0; i < excluded.Count; i++) parameters.Add(new QueryParameter("@excluded" + i, excluded[i]));
            }

            ScopedEnumerationFilter tenant = new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, tenant, false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM escalations" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<Escalation> page = total <= query.Offset ? new List<Escalation>() : await _Sql.QueryAsync("SELECT " + _Columns + " FROM escalations" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            return EnumerationResult<Escalation>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<Escalation>> EnumerateOpenAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync("state = 'Open'", null, " ORDER BY held_since_utc, id", limit, token);
        }

        /// <inheritdoc />
        public async Task<Escalation> CreateAsync(Escalation escalation, EscalationStep step, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            ArgumentNullException.ThrowIfNull(step);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO escalations (" + _Columns + ") VALUES (@id, @tenant_id, @state, @question, @context_text, @options_json, @recommendation, @severity, @blocking, @language, @level, @holder_employee_id, @held_since_utc, @mission_id, @voyage_id, @conversation_id, @turn_id, @user_id, @question_key, @answer_option, @answer_text, @answered_by_employee_id, @answered_by_user_id, @answered_utc, @employee_id, @revision_id, @executive_id, @lineage_id, @objective_id, @duty, @trigger_kind, @login_id, @created_utc, @last_update_utc);", cmd => Bind(cmd, escalation), token).ConfigureAwait(false);
                await InsertStepAsync(conn, tx, escalation, step, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return escalation;
        }

        /// <inheritdoc />
        public async Task<bool> TryUpdateAsync(Escalation escalation, string? expectedHolderEmployeeId, EscalationStep step, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(escalation);
            ArgumentNullException.ThrowIfNull(step);
            escalation.LastUpdateUtc = DateTime.UtcNow;
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE escalations SET state = @state, question = @question, context_text = @context_text, options_json = @options_json, recommendation = @recommendation, severity = @severity, blocking = @blocking, language = @language, level = @level, holder_employee_id = @holder_employee_id, held_since_utc = @held_since_utc, mission_id = @mission_id, voyage_id = @voyage_id, conversation_id = @conversation_id, turn_id = @turn_id, user_id = @user_id, question_key = @question_key, answer_option = @answer_option, answer_text = @answer_text, answered_by_employee_id = @answered_by_employee_id, answered_by_user_id = @answered_by_user_id, answered_utc = @answered_utc, employee_id = @employee_id, revision_id = @revision_id, executive_id = @executive_id, lineage_id = @lineage_id, objective_id = @objective_id, duty = @duty, trigger_kind = @trigger_kind, login_id = @login_id, last_update_utc = @last_update_utc WHERE id = @id AND state = 'Open' AND COALESCE(holder_employee_id, '') = @expected;", cmd =>
                {
                    Bind(cmd, escalation);
                    _Sql.Add(cmd, "@expected", expectedHolderEmployeeId ?? String.Empty);
                }, token).ConfigureAwait(false);
                if (changed == 1) await InsertStepAsync(conn, tx, escalation, step, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public Task<List<EscalationStep>> EnumerateStepsAsync(string escalationId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT id, escalation_id, tenant_id, sequence, step, by_employee_id, by_user_id, to_employee_id, text, created_utc FROM escalation_steps WHERE escalation_id = @escalation ORDER BY sequence " + _Sql.Page(0, limit) + ";",
                cmd => _Sql.Add(cmd, "@escalation", escalationId), reader => new EscalationStep
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    EscalationId = BlackBoxSqlDialect.ReadString(reader["escalation_id"]) ?? String.Empty,
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                    Sequence = BlackBoxSqlDialect.ReadNullableInt(reader["sequence"]) ?? 0,
                    Step = BlackBoxSqlDialect.ReadEnum(reader["step"], EscalationStepEnum.Raised),
                    ByEmployeeId = BlackBoxSqlDialect.ReadString(reader["by_employee_id"]),
                    ByUserId = BlackBoxSqlDialect.ReadString(reader["by_user_id"]),
                    ToEmployeeId = BlackBoxSqlDialect.ReadString(reader["to_employee_id"]),
                    Text = BlackBoxSqlDialect.ReadString(reader["text"]),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
                }, token);
        }

        /// <inheritdoc />
        public Task<List<Escalation>> EnumerateSameAsync(string? tenantId, string? raisedByEmployeeId, string? lineageId, string? missionId, string questionKey, CancellationToken token = default)
        {
            return QueryAsync("question_key = @key AND COALESCE(tenant_id, '') = @tenant AND COALESCE(employee_id, '') = @employee AND COALESCE(lineage_id, mission_id, '') = @scope", cmd =>
            {
                _Sql.Add(cmd, "@key", questionKey);
                _Sql.Add(cmd, "@tenant", tenantId ?? String.Empty);
                _Sql.Add(cmd, "@employee", raisedByEmployeeId ?? String.Empty);
                _Sql.Add(cmd, "@scope", lineageId ?? missionId ?? String.Empty);
            }, " ORDER BY created_utc DESC, id DESC", 100, token);
        }

        /// <inheritdoc />
        public Task<List<Escalation>> EnumerateByMissionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) return Task.FromResult(new List<Escalation>());
            return QueryAsync("mission_id = @mission", cmd => _Sql.Add(cmd, "@mission", missionId), " ORDER BY created_utc DESC, id DESC", 100, token);
        }

        /// <inheritdoc />
        public async Task<long> CountByLineagesAsync(IReadOnlyList<string> lineageIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineageIds);
            long count = 0;
            foreach (string[] batch in lineageIds.Chunk(LineageIdSql.MaxIds))
                count += await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM escalations WHERE lineage_id IN (" + LineageIdSql.Names(batch) + ");", cmd => LineageIdSql.Bind(_Sql, cmd, batch), token).ConfigureAwait(false);
            return count;
        }

        private async Task InsertStepAsync(DbConnection conn, DbTransaction tx, Escalation escalation, EscalationStep step, CancellationToken token)
        {
            step.EscalationId = escalation.Id;
            step.TenantId = escalation.TenantId;
            step.Sequence = (int)await _Sql.ScalarLongAsync(conn, tx, "SELECT COALESCE(MAX(sequence), 0) + 1 FROM escalation_steps WHERE escalation_id = @escalation;", cmd => _Sql.Add(cmd, "@escalation", escalation.Id), token).ConfigureAwait(false);
            await _Sql.ExecuteAsync(conn, tx, "INSERT INTO escalation_steps (id, escalation_id, tenant_id, sequence, step, by_employee_id, by_user_id, to_employee_id, text, created_utc) VALUES (@id, @escalation, @tenant, @sequence, @step, @by_employee, @by_user, @to, @text, @created);", cmd =>
            {
                _Sql.Add(cmd, "@id", step.Id);
                _Sql.Add(cmd, "@escalation", step.EscalationId);
                _Sql.Add(cmd, "@tenant", step.TenantId);
                _Sql.Add(cmd, "@sequence", step.Sequence);
                _Sql.Add(cmd, "@step", step.Step.ToString());
                _Sql.Add(cmd, "@by_employee", step.ByEmployeeId);
                _Sql.Add(cmd, "@by_user", step.ByUserId);
                _Sql.Add(cmd, "@to", step.ToEmployeeId);
                _Sql.Add(cmd, "@text", DeliveredSecrets.Redact(step.Text, RedactionStreamEnum.Message));
                _Sql.AddDate(cmd, "@created", step.CreatedUtc);
            }, token).ConfigureAwait(false);
        }

        private static List<EscalationOption> ReadOptions(string? json)
        {
            return String.IsNullOrEmpty(json) ? new List<EscalationOption>() : JsonSerializer.Deserialize<List<EscalationOption>>(json) ?? new List<EscalationOption>();
        }

        private Task<List<Escalation>> QueryAsync(string where, Action<DbCommand>? bind, string orderBy, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM escalations WHERE " + where + orderBy + " " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private void Bind(DbCommand cmd, Escalation record)
        {
            _Sql.Add(cmd, "@id", record.Id);
            _Sql.Add(cmd, "@tenant_id", record.TenantId);
            _Sql.Add(cmd, "@state", record.State.ToString());
            _Sql.Add(cmd, "@question", DeliveredSecrets.Redact(record.Question, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@context_text", DeliveredSecrets.Redact(record.Context, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@options_json", DeliveredSecrets.Redact(record.Options.Count == 0 ? null : JsonSerializer.Serialize(record.Options), RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@recommendation", record.Recommendation);
            _Sql.Add(cmd, "@severity", record.Severity.ToString());
            _Sql.Add(cmd, "@blocking", record.Blocking ? 1 : 0);
            _Sql.Add(cmd, "@language", record.Language);
            _Sql.Add(cmd, "@level", record.Level.ToString());
            _Sql.Add(cmd, "@holder_employee_id", record.HolderEmployeeId);
            _Sql.AddDate(cmd, "@held_since_utc", record.HeldSinceUtc);
            _Sql.Add(cmd, "@mission_id", record.MissionId);
            _Sql.Add(cmd, "@voyage_id", record.VoyageId);
            _Sql.Add(cmd, "@conversation_id", record.ConversationId);
            _Sql.Add(cmd, "@turn_id", record.TurnId);
            _Sql.Add(cmd, "@user_id", record.UserId);
            _Sql.Add(cmd, "@question_key", record.QuestionKey);
            _Sql.Add(cmd, "@answer_option", record.AnswerOption);
            _Sql.Add(cmd, "@answer_text", DeliveredSecrets.Redact(record.AnswerText, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@answered_by_employee_id", record.AnsweredByEmployeeId);
            _Sql.Add(cmd, "@answered_by_user_id", record.AnsweredByUserId);
            _Sql.AddDate(cmd, "@answered_utc", record.AnsweredUtc);
            _Sql.Add(cmd, "@employee_id", record.EmployeeId);
            _Sql.Add(cmd, "@revision_id", record.RevisionId);
            _Sql.Add(cmd, "@executive_id", record.ExecutiveId);
            _Sql.Add(cmd, "@lineage_id", record.LineageId);
            _Sql.Add(cmd, "@objective_id", record.ObjectiveId);
            _Sql.Add(cmd, "@duty", record.Duty?.ToString());
            _Sql.Add(cmd, "@trigger_kind", record.TriggerKind?.ToString());
            _Sql.Add(cmd, "@login_id", record.LoginId);
            _Sql.AddDate(cmd, "@created_utc", record.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", record.LastUpdateUtc);
        }

        private Escalation Map(DbDataReader reader)
        {
            return new Escalation
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], EscalationStateEnum.Cancelled),
                Question = BlackBoxSqlDialect.ReadString(reader["question"]) ?? String.Empty,
                Context = BlackBoxSqlDialect.ReadString(reader["context_text"]),
                Options = ReadOptions(BlackBoxSqlDialect.ReadString(reader["options_json"])),
                Recommendation = BlackBoxSqlDialect.ReadNullableInt(reader["recommendation"]),
                Severity = BlackBoxSqlDialect.ReadEnum(reader["severity"], EscalationSeverityEnum.Normal),
                Blocking = BlackBoxSqlDialect.ReadBool(reader["blocking"], false),
                Language = BlackBoxSqlDialect.ReadString(reader["language"]),
                Level = BlackBoxSqlDialect.ReadEnum(reader["level"], EscalationLevelEnum.Person),
                HolderEmployeeId = BlackBoxSqlDialect.ReadString(reader["holder_employee_id"]),
                HeldSinceUtc = _Sql.ReadDate(reader["held_since_utc"]) ?? DateTime.MinValue,
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                QuestionKey = BlackBoxSqlDialect.ReadString(reader["question_key"]) ?? String.Empty,
                AnswerOption = BlackBoxSqlDialect.ReadNullableInt(reader["answer_option"]),
                AnswerText = BlackBoxSqlDialect.ReadString(reader["answer_text"]),
                AnsweredByEmployeeId = BlackBoxSqlDialect.ReadString(reader["answered_by_employee_id"]),
                AnsweredByUserId = BlackBoxSqlDialect.ReadString(reader["answered_by_user_id"]),
                AnsweredUtc = _Sql.ReadDate(reader["answered_utc"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]),
                Duty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["duty"]),
                TriggerKind = BlackBoxSqlDialect.ReadNullableEnum<WorkTriggerKindEnum>(reader["trigger_kind"]),
                LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
