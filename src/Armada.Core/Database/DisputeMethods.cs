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
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Disputes on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class DisputeMethods : IDisputeMethods
    {
        private const string _Columns = "id, tenant_id, state, subject, blocking, author_employee_id, author_text, author_evidence, addressee_employee_id, addressee_text, addressee_evidence, level, holder_employee_id, held_since_utc, mission_id, voyage_id, user_id, finding_key, decision, decision_reason, decided_by_employee_id, decided_by_user_id, decided_utc, employee_id, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal DisputeMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Dispute?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), "", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Dispute>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, DisputeCriteria? criteria = null, CancellationToken token = default)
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
                conditions.Add("(author_employee_id = @either OR addressee_employee_id = @either OR holder_employee_id = @either OR decided_by_employee_id = @either)");
                parameters.Add(new QueryParameter("@either", criteria.EmployeeId));
            }

            if (criteria?.ReaderEmployeeId != null)
            {
                conditions.Add("(author_employee_id = @reader OR addressee_employee_id = @reader OR holder_employee_id = @reader OR decided_by_employee_id = @reader)");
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
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM disputes" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<Dispute> page = total <= query.Offset ? new List<Dispute>() : await _Sql.QueryAsync("SELECT " + _Columns + " FROM disputes" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            return EnumerationResult<Dispute>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<Dispute>> EnumerateOpenAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync("state = 'Open'", null, " ORDER BY held_since_utc, id", limit, token);
        }

        /// <inheritdoc />
        public async Task<Dispute> CreateAsync(Dispute dispute, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(dispute);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO disputes (" + _Columns + ") VALUES (@id, @tenant_id, @state, @subject, @blocking, @author_employee_id, @author_text, @author_evidence, @addressee_employee_id, @addressee_text, @addressee_evidence, @level, @holder_employee_id, @held_since_utc, @mission_id, @voyage_id, @user_id, @finding_key, @decision, @decision_reason, @decided_by_employee_id, @decided_by_user_id, @decided_utc, @employee_id, COALESCE(@revision_id, (SELECT revision_id FROM missions WHERE id = @mission_id AND employee_id = @employee_id), (SELECT current_revision_id FROM employees WHERE id = @employee_id)), @executive_id, @lineage_id, @objective_id, COALESCE(@duty, (SELECT duty FROM missions WHERE id = @mission_id AND employee_id = @employee_id), (SELECT 'General' FROM employees WHERE id = @employee_id)), @trigger_kind, @login_id, @created_utc, @last_update_utc);", cmd => Bind(cmd, dispute), token), token).ConfigureAwait(false);
            return dispute;
        }

        /// <inheritdoc />
        public async Task<bool> TryUpdateAsync(Dispute dispute, string? expectedHolderEmployeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(dispute);
            dispute.LastUpdateUtc = DateTime.UtcNow;
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE disputes SET state = @state, subject = @subject, blocking = @blocking, author_employee_id = @author_employee_id, author_text = @author_text, author_evidence = @author_evidence, addressee_employee_id = @addressee_employee_id, addressee_text = @addressee_text, addressee_evidence = @addressee_evidence, level = @level, holder_employee_id = @holder_employee_id, held_since_utc = @held_since_utc, mission_id = @mission_id, voyage_id = @voyage_id, user_id = @user_id, finding_key = @finding_key, decision = @decision, decision_reason = @decision_reason, decided_by_employee_id = @decided_by_employee_id, decided_by_user_id = @decided_by_user_id, decided_utc = @decided_utc, employee_id = @employee_id, revision_id = @revision_id, executive_id = @executive_id, lineage_id = @lineage_id, objective_id = @objective_id, duty = @duty, trigger_kind = @trigger_kind, login_id = @login_id, last_update_utc = @last_update_utc WHERE id = @id AND state = 'Open' AND COALESCE(holder_employee_id, '') = @expected;", cmd =>
                {
                    Bind(cmd, dispute);
                    _Sql.Add(cmd, "@expected", expectedHolderEmployeeId ?? String.Empty);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public async Task<Dispute?> FindDecidedAsync(string? tenantId, string? lineageId, string findingKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(findingKey)) return null;
            return (await QueryAsync("state = 'Decided' AND finding_key = @key AND COALESCE(tenant_id, '') = @tenant AND COALESCE(lineage_id, '') = @lineage", cmd =>
            {
                _Sql.Add(cmd, "@key", findingKey);
                _Sql.Add(cmd, "@tenant", tenantId ?? String.Empty);
                _Sql.Add(cmd, "@lineage", lineageId ?? String.Empty);
            }, " ORDER BY decided_utc DESC, id", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<long> CountByLineagesAsync(IReadOnlyList<string> lineageIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineageIds);
            long count = 0;
            foreach (string[] batch in lineageIds.Chunk(LineageIdSql.MaxIds))
                count += await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM disputes WHERE lineage_id IN (" + LineageIdSql.Names(batch) + ");", cmd => LineageIdSql.Bind(_Sql, cmd, batch), token).ConfigureAwait(false);
            return count;
        }

        private Task<List<Dispute>> QueryAsync(string where, Action<DbCommand>? bind, string orderBy, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM disputes WHERE " + where + orderBy + " " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private void Bind(DbCommand cmd, Dispute record)
        {
            _Sql.Add(cmd, "@id", record.Id);
            _Sql.Add(cmd, "@tenant_id", record.TenantId);
            _Sql.Add(cmd, "@state", record.State.ToString());
            _Sql.Add(cmd, "@subject", DeliveredSecrets.Redact(record.Subject, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@blocking", record.Blocking ? 1 : 0);
            _Sql.Add(cmd, "@author_employee_id", record.Author.EmployeeId);
            _Sql.Add(cmd, "@author_text", DeliveredSecrets.Redact(record.Author.Text, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@author_evidence", DeliveredSecrets.Redact(record.Author.Evidence, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@addressee_employee_id", record.Addressee.EmployeeId);
            _Sql.Add(cmd, "@addressee_text", DeliveredSecrets.Redact(record.Addressee.Text, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@addressee_evidence", DeliveredSecrets.Redact(record.Addressee.Evidence, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@level", record.Level.ToString());
            _Sql.Add(cmd, "@holder_employee_id", record.HolderEmployeeId);
            _Sql.AddDate(cmd, "@held_since_utc", record.HeldSinceUtc);
            _Sql.Add(cmd, "@mission_id", record.MissionId);
            _Sql.Add(cmd, "@voyage_id", record.VoyageId);
            _Sql.Add(cmd, "@user_id", record.UserId);
            _Sql.Add(cmd, "@finding_key", record.FindingKey);
            _Sql.Add(cmd, "@decision", record.Decision?.ToString());
            _Sql.Add(cmd, "@decision_reason", DeliveredSecrets.Redact(record.DecisionReason, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@decided_by_employee_id", record.DecidedByEmployeeId);
            _Sql.Add(cmd, "@decided_by_user_id", record.DecidedByUserId);
            _Sql.AddDate(cmd, "@decided_utc", record.DecidedUtc);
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

        private Dispute Map(DbDataReader reader)
        {
            return new Dispute
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], DisputeStateEnum.Cancelled),
                Subject = BlackBoxSqlDialect.ReadString(reader["subject"]) ?? String.Empty,
                Blocking = BlackBoxSqlDialect.ReadBool(reader["blocking"], false),
                Author = new DisputePosition { EmployeeId = BlackBoxSqlDialect.ReadString(reader["author_employee_id"]), Text = BlackBoxSqlDialect.ReadString(reader["author_text"]) ?? String.Empty, Evidence = BlackBoxSqlDialect.ReadString(reader["author_evidence"]) },
                Addressee = new DisputePosition { EmployeeId = BlackBoxSqlDialect.ReadString(reader["addressee_employee_id"]), Text = BlackBoxSqlDialect.ReadString(reader["addressee_text"]) ?? String.Empty, Evidence = BlackBoxSqlDialect.ReadString(reader["addressee_evidence"]) },
                Level = BlackBoxSqlDialect.ReadEnum(reader["level"], EscalationLevelEnum.Person),
                HolderEmployeeId = BlackBoxSqlDialect.ReadString(reader["holder_employee_id"]),
                HeldSinceUtc = _Sql.ReadDate(reader["held_since_utc"]) ?? DateTime.MinValue,
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                FindingKey = BlackBoxSqlDialect.ReadString(reader["finding_key"]),
                Decision = BlackBoxSqlDialect.ReadNullableEnum<DisputeDecisionEnum>(reader["decision"]),
                DecisionReason = BlackBoxSqlDialect.ReadString(reader["decision_reason"]),
                DecidedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["decided_by_employee_id"]),
                DecidedByUserId = BlackBoxSqlDialect.ReadString(reader["decided_by_user_id"]),
                DecidedUtc = _Sql.ReadDate(reader["decided_utc"]),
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
