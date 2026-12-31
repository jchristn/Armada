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
    /// Triggers and their child rows, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class TriggerMethods : ITriggerMethods
    {
        private const string _Table = TriggersSchema.Table;
        private const string _Columns = "id, tenant_id, name, kind, enabled, target_kind, employee_id, standing_order_id, pipeline_id, vessel_id, intake_action, filter_value, chat_link_id, chat_sender, secret_id, rate_per_minute, created_by_user_id, updated_by_user_id, last_fired_utc, last_outcome, created_utc, last_update_utc, work_employee_id, work_duty";
        private readonly BlackBoxSqlDialect _Sql;

        internal TriggerMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Trigger> CreateAsync(Trigger trigger, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES (@id, @tenant_id, @name, @kind, @enabled, @target_kind, @employee_id, @standing_order_id, @pipeline_id, @vessel_id, @intake_action, @filter_value, @chat_link_id, @chat_sender, @secret_id, @rate_per_minute, @created_by_user_id, @updated_by_user_id, @last_fired_utc, @last_outcome, @created_utc, @last_update_utc, @work_employee_id, @work_duty);",
                    cmd => Bind(cmd, trigger), token).ConfigureAwait(false);
                await WriteChildrenAsync(conn, tx, trigger, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return trigger;
        }

        /// <inheritdoc />
        public async Task<Trigger> UpdateAsync(Trigger trigger, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            trigger.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET name = @name, enabled = @enabled, target_kind = @target_kind, employee_id = @employee_id, standing_order_id = @standing_order_id, "
                    + "pipeline_id = @pipeline_id, vessel_id = @vessel_id, intake_action = @intake_action, filter_value = @filter_value, chat_link_id = @chat_link_id, chat_sender = @chat_sender, secret_id = @secret_id, rate_per_minute = @rate_per_minute, work_employee_id = @work_employee_id, work_duty = @work_duty, "
                    + "updated_by_user_id = @updated_by_user_id, last_update_utc = @last_update_utc WHERE id = @id AND tenant_id = @tenant_id;", cmd => Bind(cmd, trigger), token).ConfigureAwait(false);
                await DeleteChildrenAsync(conn, tx, trigger.Id, token).ConfigureAwait(false);
                await WriteChildrenAsync(conn, tx, trigger, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return trigger;
        }

        /// <inheritdoc />
        public async Task<Trigger?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<Trigger> found = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false);
            return await WithChildrenAsync(found.FirstOrDefault(), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Trigger?> ReadByIdAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<Trigger> found = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false);
            return await WithChildrenAsync(found.FirstOrDefault(), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Trigger?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            List<Trigger> found = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND name = @name;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", name);
            }, FromReader, token).ConfigureAwait(false);
            return await WithChildrenAsync(found.FirstOrDefault(), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
                if (deleted > 0) await DeleteChildrenAsync(conn, tx, id, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Trigger>> EnumerateAsync(EnumerationQuery query, string? tenantId, TriggerCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            if (criteria?.Enabled != null) conditions.Add("enabled = @enabled");
            if (!String.IsNullOrEmpty(criteria?.EmployeeId)) conditions.Add("employee_id = @employee_id");
            if (criteria?.Kind != null) conditions.Add("kind = @kind");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
                if (criteria?.Enabled != null) _Sql.Add(cmd, "@enabled", criteria.Enabled.Value ? 1 : 0);
                if (!String.IsNullOrEmpty(criteria?.EmployeeId)) _Sql.Add(cmd, "@employee_id", criteria.EmployeeId);
                if (criteria?.Kind != null) _Sql.Add(cmd, "@kind", criteria.Kind.Value.ToString());
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<Trigger> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            foreach (Trigger trigger in page) await WithChildrenAsync(trigger, token).ConfigureAwait(false);
            return EnumerationResult<Trigger>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<List<Trigger>> EnumerateEnabledAsync(TriggerKindEnum kind, CancellationToken token = default)
        {
            List<Trigger> found = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE kind = @kind AND enabled = 1 ORDER BY created_utc ASC;",
                cmd => _Sql.Add(cmd, "@kind", kind.ToString()), FromReader, token).ConfigureAwait(false);
            foreach (Trigger trigger in found) await WithChildrenAsync(trigger, token).ConfigureAwait(false);
            return found;
        }

        /// <inheritdoc />
        public Task<long> CountAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE tenant_id = @tenant_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), token);
        }

        /// <inheritdoc />
        public Task RecordFiredAsync(string id, DateTime firedUtc, TriggerFireOutcomeEnum outcome, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_fired_utc = @fired, last_outcome = @outcome WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.AddDate(cmd, "@fired", firedUtc);
                _Sql.Add(cmd, "@outcome", outcome.ToString());
            }, token), token);
        }

        private async Task WriteChildrenAsync(DbConnection conn, DbTransaction tx, Trigger trigger, CancellationToken token)
        {
            foreach (AuthorityKindEnum kind in trigger.AuthorityKinds.Distinct())
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + TriggersSchema.AuthorityKindsTable + " (trigger_id, kind) VALUES (@trigger_id, @kind);", cmd =>
                {
                    _Sql.Add(cmd, "@trigger_id", trigger.Id);
                    _Sql.Add(cmd, "@kind", kind.ToString());
                }, token).ConfigureAwait(false);
            }

            foreach (string type in trigger.EventTypes.Distinct(StringComparer.Ordinal))
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + TriggersSchema.EventTypesTable + " (trigger_id, event_type) VALUES (@trigger_id, @event_type);", cmd =>
                {
                    _Sql.Add(cmd, "@trigger_id", trigger.Id);
                    _Sql.Add(cmd, "@event_type", type);
                }, token).ConfigureAwait(false);
            }

            for (int i = 0; i < trigger.LabelMappings.Count; i++)
            {
                TriggerLabelMapping mapping = trigger.LabelMappings[i];
                int order = i;
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + TriggersSchema.LabelMappingsTable + " (trigger_id, sort_order, label, objective_kind, objective_priority) VALUES (@trigger_id, @sort_order, @label, @objective_kind, @objective_priority);", cmd =>
                {
                    _Sql.Add(cmd, "@trigger_id", trigger.Id);
                    _Sql.Add(cmd, "@sort_order", order);
                    _Sql.Add(cmd, "@label", mapping.Label);
                    _Sql.Add(cmd, "@objective_kind", mapping.Kind?.ToString());
                    _Sql.Add(cmd, "@objective_priority", mapping.Priority?.ToString());
                }, token).ConfigureAwait(false);
            }
        }

        private async Task DeleteChildrenAsync(DbConnection conn, DbTransaction tx, string id, CancellationToken token)
        {
            foreach (string table in new[] { TriggersSchema.AuthorityKindsTable, TriggersSchema.EventTypesTable, TriggersSchema.LabelMappingsTable })
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE trigger_id = @trigger_id;", cmd => _Sql.Add(cmd, "@trigger_id", id), token).ConfigureAwait(false);
        }

        private async Task<Trigger?> WithChildrenAsync(Trigger? trigger, CancellationToken token)
        {
            if (trigger == null) return null;
            trigger.AuthorityKinds = (await _Sql.QueryAsync("SELECT kind FROM " + TriggersSchema.AuthorityKindsTable + " WHERE trigger_id = @trigger_id ORDER BY kind;",
                cmd => _Sql.Add(cmd, "@trigger_id", trigger.Id), r => BlackBoxSqlDialect.ReadNullableEnum<AuthorityKindEnum>(r["kind"]), token).ConfigureAwait(false))
                .Where(k => k.HasValue).Select(k => k!.Value).ToList();
            trigger.EventTypes = (await _Sql.QueryAsync("SELECT event_type FROM " + TriggersSchema.EventTypesTable + " WHERE trigger_id = @trigger_id ORDER BY event_type;",
                cmd => _Sql.Add(cmd, "@trigger_id", trigger.Id), r => BlackBoxSqlDialect.ReadString(r["event_type"]) ?? "", token).ConfigureAwait(false))
                .Where(t => t.Length > 0).ToList();
            trigger.LabelMappings = await _Sql.QueryAsync("SELECT * FROM " + TriggersSchema.LabelMappingsTable + " WHERE trigger_id = @trigger_id ORDER BY sort_order;",
                cmd => _Sql.Add(cmd, "@trigger_id", trigger.Id), r => new TriggerLabelMapping
                {
                    Label = BlackBoxSqlDialect.ReadString(r["label"]) ?? "",
                    Kind = BlackBoxSqlDialect.ReadNullableEnum<ObjectiveKindEnum>(r["objective_kind"]),
                    Priority = BlackBoxSqlDialect.ReadNullableEnum<ObjectivePriorityEnum>(r["objective_priority"])
                }, token).ConfigureAwait(false);
            return trigger;
        }

        private void Bind(DbCommand cmd, Trigger trigger)
        {
            _Sql.Add(cmd, "@id", trigger.Id);
            _Sql.Add(cmd, "@tenant_id", trigger.TenantId);
            _Sql.Add(cmd, "@name", trigger.Name);
            _Sql.Add(cmd, "@kind", trigger.Kind.ToString());
            _Sql.Add(cmd, "@enabled", trigger.Enabled ? 1 : 0);
            _Sql.Add(cmd, "@target_kind", trigger.TargetKind.ToString());
            _Sql.Add(cmd, "@employee_id", trigger.EmployeeId);
            _Sql.Add(cmd, "@standing_order_id", trigger.StandingOrderId);
            _Sql.Add(cmd, "@pipeline_id", trigger.PipelineId);
            _Sql.Add(cmd, "@vessel_id", trigger.VesselId);
            _Sql.Add(cmd, "@intake_action", trigger.IntakeAction?.ToString());
            _Sql.Add(cmd, "@filter_value", trigger.Filter);
            _Sql.Add(cmd, "@chat_link_id", trigger.ChatLinkId);
            _Sql.Add(cmd, "@chat_sender", trigger.ChatSender);
            _Sql.Add(cmd, "@secret_id", trigger.SecretId);
            _Sql.Add(cmd, "@rate_per_minute", trigger.RatePerMinute);
            _Sql.Add(cmd, "@created_by_user_id", trigger.CreatedByUserId);
            _Sql.Add(cmd, "@updated_by_user_id", trigger.UpdatedByUserId);
            _Sql.AddDate(cmd, "@last_fired_utc", trigger.LastFiredUtc);
            _Sql.Add(cmd, "@last_outcome", trigger.LastOutcome?.ToString());
            _Sql.AddDate(cmd, "@created_utc", trigger.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", trigger.LastUpdateUtc);
            _Sql.Add(cmd, "@work_employee_id", trigger.WorkEmployeeId);
            _Sql.Add(cmd, "@work_duty", trigger.WorkDuty?.ToString());
        }

        private Trigger FromReader(DbDataReader reader)
        {
            string? secretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]);
            return new Trigger
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? "",
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], TriggerKindEnum.Webhook),
                Enabled = BlackBoxSqlDialect.ReadLong(reader["enabled"], 1) != 0,
                TargetKind = BlackBoxSqlDialect.ReadEnum(reader["target_kind"], TriggerTargetKindEnum.Employee),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]) ?? "",
                StandingOrderId = BlackBoxSqlDialect.ReadString(reader["standing_order_id"]),
                PipelineId = BlackBoxSqlDialect.ReadString(reader["pipeline_id"]),
                WorkEmployeeId = BlackBoxSqlDialect.ReadString(reader["work_employee_id"]),
                WorkDuty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["work_duty"]),
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                IntakeAction = BlackBoxSqlDialect.ReadNullableEnum<TriggerIntakeActionEnum>(reader["intake_action"]),
                Filter = BlackBoxSqlDialect.ReadString(reader["filter_value"]),
                ChatLinkId = BlackBoxSqlDialect.ReadString(reader["chat_link_id"]),
                ChatSender = BlackBoxSqlDialect.ReadString(reader["chat_sender"]),
                SecretId = secretId,
                HasSigningSecret = !String.IsNullOrEmpty(secretId),
                RatePerMinute = (int)BlackBoxSqlDialect.ReadLong(reader["rate_per_minute"], Trigger.DefaultRatePerMinute),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                UpdatedByUserId = BlackBoxSqlDialect.ReadString(reader["updated_by_user_id"]),
                LastFiredUtc = _Sql.ReadDate(reader["last_fired_utc"]),
                LastOutcome = BlackBoxSqlDialect.ReadNullableEnum<TriggerFireOutcomeEnum>(reader["last_outcome"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
