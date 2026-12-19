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
    /// The fires of triggers, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class TriggerFireMethods : ITriggerFireMethods
    {
        private const string _Table = TriggersSchema.FiresTable;
        private const string _Columns = "id, tenant_id, trigger_id, kind, outcome, result, result_message, started_kind, started_id, batch_fire_id, is_test, delivery_id, event_name, event_action, source_id, summary, payload_bytes, payload, "
            + "employee_id, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc, delivered_utc, trace_parent";
        private const string _ListColumns = "id, tenant_id, trigger_id, kind, outcome, result, result_message, started_kind, started_id, batch_fire_id, is_test, delivery_id, event_name, event_action, source_id, summary, payload_bytes, "
            + "employee_id, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc, delivered_utc, trace_parent";
        private readonly BlackBoxSqlDialect _Sql;

        internal TriggerFireMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<TriggerFire> CreateAsync(TriggerFire fire, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(fire);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES ("
                + "@id, @tenant_id, @trigger_id, @kind, @outcome, @result, @result_message, @started_kind, @started_id, @batch_fire_id, @is_test, @delivery_id, @event_name, @event_action, @source_id, @summary, @payload_bytes, @payload, "
                + "@employee_id, @revision_id, @executive_id, @lineage_id, @objective_id, @duty, @trigger_kind, @login_id, @created_utc, @delivered_utc, @trace_parent);",
                cmd => Bind(cmd, fire), token), token).ConfigureAwait(false);
            return fire;
        }

        /// <inheritdoc />
        public Task UpdateResultAsync(TriggerFire fire, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(fire);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table
                + " SET result = @result, result_message = @result_message, started_kind = @started_kind, started_id = @started_id, batch_fire_id = @batch_fire_id, "
                + "lineage_id = @lineage_id, objective_id = @objective_id, delivered_utc = @delivered_utc WHERE id = @id;", cmd => Bind(cmd, fire), token), token);
        }

        /// <inheritdoc />
        public async Task<TriggerFire?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, r => FromReader(r, true), token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<bool> ExistsDeliveryAsync(string triggerId, string deliveryId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(triggerId)) throw new ArgumentNullException(nameof(triggerId));
            if (String.IsNullOrEmpty(deliveryId)) throw new ArgumentNullException(nameof(deliveryId));
            return await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE trigger_id = @trigger_id AND delivery_id = @delivery_id;", cmd =>
            {
                _Sql.Add(cmd, "@trigger_id", triggerId);
                _Sql.Add(cmd, "@delivery_id", deliveryId);
            }, token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<TriggerFire>> EnumerateAsync(EnumerationQuery query, string? tenantId, TriggerCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            if (!String.IsNullOrEmpty(criteria?.TriggerId)) conditions.Add("trigger_id = @trigger_id");
            if (criteria?.Outcome != null) conditions.Add("outcome = @outcome");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
                if (!String.IsNullOrEmpty(criteria?.TriggerId)) _Sql.Add(cmd, "@trigger_id", criteria.TriggerId);
                if (criteria?.Outcome != null) _Sql.Add(cmd, "@outcome", criteria.Outcome.Value.ToString());
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<TriggerFire> page = await _Sql.QueryAsync("SELECT " + _ListColumns + " FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";",
                bind, r => FromReader(r, false), token).ConfigureAwait(false);
            return EnumerationResult<TriggerFire>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<TriggerFire>> EnumerateWaitingAsync(int limit, CancellationToken token = default)
        {
            // The triggers take turns: one that is flooded does not keep the fires of the others off the page.
            return _Sql.QueryAsync("SELECT f.* FROM " + _Table + " f JOIN (SELECT id, ROW_NUMBER() OVER (PARTITION BY trigger_id ORDER BY created_utc, id) AS place FROM " + _Table + " WHERE result = @result) p ON p.id = f.id ORDER BY p.place, f.created_utc, f.id" + _Sql.Page(0, Math.Max(1, limit)) + ";",
                cmd => _Sql.Add(cmd, "@result", TriggerFireResultEnum.Waiting.ToString()), r => FromReader(r, true), token);
        }

        /// <inheritdoc />
        public Task<List<TriggerFire>> EnumerateRecentAsync(string triggerId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(triggerId)) throw new ArgumentNullException(nameof(triggerId));
            return _Sql.QueryAsync("SELECT " + _ListColumns + " FROM " + _Table + " WHERE trigger_id = @trigger_id AND is_test = 0 ORDER BY created_utc DESC, id DESC" + _Sql.Page(0, Math.Max(1, limit)) + ";",
                cmd => _Sql.Add(cmd, "@trigger_id", triggerId), r => FromReader(r, false), token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteBeforeAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE created_utc < @before AND (result IS NULL OR result <> @waiting);", cmd =>
                {
                    _Sql.AddDate(cmd, "@before", beforeUtc);
                    _Sql.Add(cmd, "@waiting", TriggerFireResultEnum.Waiting.ToString());
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        /// <inheritdoc />
        public Task<long> CountToldSinceAsync(string tenantId, string? employeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.ScalarLongAsync("SELECT COUNT(DISTINCT COALESCE(batch_fire_id, id)) FROM " + _Table + " WHERE tenant_id = @tenant_id AND delivered_utc >= @since AND started_kind = @wake AND started_id LIKE 'cnv_%'"
                + (employeeId == null ? "" : " AND employee_id = @employee_id") + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
                _Sql.Add(cmd, "@wake", TriggerStartKindEnum.Wake.ToString());
                if (employeeId != null) _Sql.Add(cmd, "@employee_id", employeeId);
            }, token);
        }

        private void Bind(DbCommand cmd, TriggerFire fire)
        {
            _Sql.Add(cmd, "@id", fire.Id);
            _Sql.Add(cmd, "@tenant_id", fire.TenantId);
            _Sql.Add(cmd, "@trigger_id", fire.TriggerId);
            _Sql.Add(cmd, "@kind", fire.Kind.ToString());
            _Sql.Add(cmd, "@outcome", fire.Outcome.ToString());
            _Sql.Add(cmd, "@result", fire.Result?.ToString());
            _Sql.Add(cmd, "@result_message", fire.ResultMessage);
            _Sql.Add(cmd, "@started_kind", fire.StartedKind?.ToString());
            _Sql.Add(cmd, "@started_id", fire.StartedId);
            _Sql.Add(cmd, "@batch_fire_id", fire.BatchFireId);
            _Sql.Add(cmd, "@is_test", fire.IsTest ? 1 : 0);
            _Sql.Add(cmd, "@delivery_id", fire.DeliveryId);
            _Sql.Add(cmd, "@event_name", fire.EventName);
            _Sql.Add(cmd, "@event_action", fire.Action);
            _Sql.Add(cmd, "@source_id", fire.SourceId);
            _Sql.Add(cmd, "@summary", fire.Summary);
            _Sql.Add(cmd, "@payload_bytes", fire.PayloadBytes);
            _Sql.Add(cmd, "@payload", fire.Payload);
            _Sql.Add(cmd, "@trace_parent", fire.TraceParent);
            _Sql.Add(cmd, "@employee_id", fire.EmployeeId);
            _Sql.Add(cmd, "@revision_id", fire.RevisionId);
            _Sql.Add(cmd, "@executive_id", fire.ExecutiveId);
            _Sql.Add(cmd, "@lineage_id", fire.LineageId);
            _Sql.Add(cmd, "@objective_id", fire.ObjectiveId);
            _Sql.Add(cmd, "@duty", (fire.Duty ?? (fire.EmployeeId == null ? null : DutyEnum.General))?.ToString());
            _Sql.Add(cmd, "@trigger_kind", fire.TriggerKind?.ToString());
            _Sql.Add(cmd, "@login_id", fire.LoginId);
            _Sql.AddDate(cmd, "@created_utc", fire.CreatedUtc);
            _Sql.AddDate(cmd, "@delivered_utc", fire.DeliveredUtc);
        }

        private TriggerFire FromReader(DbDataReader reader, bool withPayload)
        {
            TriggerFire fire = new TriggerFire
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                TriggerId = BlackBoxSqlDialect.ReadString(reader["trigger_id"]) ?? "",
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], TriggerKindEnum.Webhook),
                Outcome = BlackBoxSqlDialect.ReadEnum(reader["outcome"], TriggerFireOutcomeEnum.Accepted),
                Result = BlackBoxSqlDialect.ReadNullableEnum<TriggerFireResultEnum>(reader["result"]),
                ResultMessage = BlackBoxSqlDialect.ReadString(reader["result_message"]),
                StartedKind = BlackBoxSqlDialect.ReadNullableEnum<TriggerStartKindEnum>(reader["started_kind"]),
                StartedId = BlackBoxSqlDialect.ReadString(reader["started_id"]),
                BatchFireId = BlackBoxSqlDialect.ReadString(reader["batch_fire_id"]),
                IsTest = BlackBoxSqlDialect.ReadLong(reader["is_test"], 0) != 0,
                DeliveryId = BlackBoxSqlDialect.ReadString(reader["delivery_id"]),
                EventName = BlackBoxSqlDialect.ReadString(reader["event_name"]),
                Action = BlackBoxSqlDialect.ReadString(reader["event_action"]),
                SourceId = BlackBoxSqlDialect.ReadString(reader["source_id"]),
                Summary = BlackBoxSqlDialect.ReadString(reader["summary"]),
                PayloadBytes = (int)BlackBoxSqlDialect.ReadLong(reader["payload_bytes"], 0),
                TraceParent = BlackBoxSqlDialect.ReadString(reader["trace_parent"]),
                Payload = withPayload ? BlackBoxSqlDialect.ReadString(reader["payload"]) : null,
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                DeliveredUtc = _Sql.ReadDate(reader["delivered_utc"])
            };
            AttributionColumns.Read(reader, AttributionColumns.All, fire);
            return fire;
        }
    }
}
