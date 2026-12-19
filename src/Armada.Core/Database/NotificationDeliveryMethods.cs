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
    /// The delivery log of notification endpoints, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class NotificationDeliveryMethods : INotificationDeliveryMethods
    {
        private const string _Table = NotificationEndpointsSchema.DeliveriesTable;
        private const string _Columns = "id, tenant_id, endpoint_id, event_name, severity, subject_type, subject_id, dedupe_key, payload, state, attempts, next_attempt_utc, status_code, error, is_test, created_utc, delivered_utc, last_update_utc, trace_parent";
        private readonly BlackBoxSqlDialect _Sql;

        internal NotificationDeliveryMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateAsync(NotificationDelivery delivery, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(delivery);
            int changed = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES (@id, @tenant, @endpoint, @event, @severity, @subject_type, @subject_id, @dedupe, @payload, @state, @attempts, @next, @status, @error, @test, @created, @delivered, @updated, @trace)"
                    + " ON CONFLICT (endpoint_id, dedupe_key) DO NOTHING;", cmd => Bind(cmd, delivery), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public async Task<NotificationDelivery?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task UpdateAsync(NotificationDelivery delivery, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(delivery);
            delivery.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table
                + " SET state = @state, attempts = @attempts, next_attempt_utc = @next, status_code = @status, error = @error, delivered_utc = @delivered, last_update_utc = @updated WHERE id = @id;",
                cmd => Bind(cmd, delivery), token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<List<NotificationDelivery>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE state = 'Pending' AND (next_attempt_utc IS NULL OR next_attempt_utc <= @now) ORDER BY created_utc, id" + _Sql.Page(0, limit) + ";",
                cmd => _Sql.AddDate(cmd, "@now", nowUtc), Map, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<NotificationDelivery>> EnumerateAsync(string endpointId, NotificationDeliveryQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            NotificationDeliveryStateEnum? state = null;
            if (!String.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse(query.Status.Trim(), true, out NotificationDeliveryStateEnum parsed))
                    throw new ArgumentException("status must be one of " + String.Join(", ", Enum.GetNames<NotificationDeliveryStateEnum>()) + ".");
                state = parsed;
            }

            List<string> conditions = new List<string> { "endpoint_id = @endpoint" };
            if (state.HasValue) conditions.Add("state = @state");
            if (!String.IsNullOrEmpty(query.EventName)) conditions.Add("event_name = @event");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = " WHERE " + String.Join(" AND ", conditions);
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@endpoint", endpointId);
                if (state.HasValue) _Sql.Add(cmd, "@state", state.Value.ToString());
                if (!String.IsNullOrEmpty(query.EventName)) _Sql.Add(cmd, "@event", query.EventName);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<NotificationDelivery> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, Map, token).ConfigureAwait(false);
            return EnumerationResult<NotificationDelivery>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<DateTime?> LastSentUtcAsync(string endpointId, string eventName, string? subjectId, CancellationToken token = default)
        {
            List<DateTime?> found = await _Sql.QueryAsync("SELECT created_utc FROM " + _Table + " WHERE endpoint_id = @endpoint AND event_name = @event AND is_test = 0"
                + (subjectId == null ? " AND subject_id IS NULL" : " AND subject_id = @subject") + " AND state IN ('Pending','Delivered') ORDER BY created_utc DESC, id DESC" + _Sql.Page(0, 1) + ";", cmd =>
                {
                    _Sql.Add(cmd, "@endpoint", endpointId);
                    _Sql.Add(cmd, "@event", eventName);
                    if (subjectId != null) _Sql.Add(cmd, "@subject", subjectId);
                }, reader => _Sql.ReadDate(reader[0]), token).ConfigureAwait(false);
            return found.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<int> DeleteFinishedBeforeAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE state <> 'Pending' AND created_utc < @before;", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private void Bind(DbCommand cmd, NotificationDelivery delivery)
        {
            _Sql.Add(cmd, "@id", delivery.Id);
            _Sql.Add(cmd, "@tenant", delivery.TenantId);
            _Sql.Add(cmd, "@endpoint", delivery.EndpointId);
            _Sql.Add(cmd, "@event", delivery.EventName);
            _Sql.Add(cmd, "@severity", delivery.Severity.ToString());
            _Sql.Add(cmd, "@subject_type", delivery.SubjectType);
            _Sql.Add(cmd, "@subject_id", delivery.SubjectId);
            _Sql.Add(cmd, "@dedupe", delivery.DedupeKey);
            _Sql.Add(cmd, "@payload", delivery.Payload);
            _Sql.Add(cmd, "@trace", delivery.TraceParent);
            _Sql.Add(cmd, "@state", delivery.State.ToString());
            _Sql.Add(cmd, "@attempts", delivery.Attempts);
            _Sql.AddDate(cmd, "@next", delivery.NextAttemptUtc);
            _Sql.Add(cmd, "@status", delivery.StatusCode);
            _Sql.Add(cmd, "@error", delivery.Error);
            _Sql.Add(cmd, "@test", delivery.IsTest ? 1 : 0);
            _Sql.AddDate(cmd, "@created", delivery.CreatedUtc);
            _Sql.AddDate(cmd, "@delivered", delivery.DeliveredUtc);
            _Sql.AddDate(cmd, "@updated", delivery.LastUpdateUtc);
        }

        private NotificationDelivery Map(DbDataReader reader)
        {
            return new NotificationDelivery
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                EndpointId = BlackBoxSqlDialect.ReadString(reader["endpoint_id"]) ?? String.Empty,
                EventName = BlackBoxSqlDialect.ReadString(reader["event_name"]) ?? String.Empty,
                Severity = BlackBoxSqlDialect.ReadEnum(reader["severity"], NotificationEventSeverityEnum.Info),
                SubjectType = BlackBoxSqlDialect.ReadString(reader["subject_type"]),
                SubjectId = BlackBoxSqlDialect.ReadString(reader["subject_id"]),
                DedupeKey = BlackBoxSqlDialect.ReadString(reader["dedupe_key"]) ?? String.Empty,
                Payload = BlackBoxSqlDialect.ReadString(reader["payload"]) ?? String.Empty,
                TraceParent = BlackBoxSqlDialect.ReadString(reader["trace_parent"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], NotificationDeliveryStateEnum.Failed),
                Attempts = BlackBoxSqlDialect.ReadNullableInt(reader["attempts"]) ?? 0,
                NextAttemptUtc = _Sql.ReadDate(reader["next_attempt_utc"]),
                StatusCode = BlackBoxSqlDialect.ReadNullableInt(reader["status_code"]),
                Error = BlackBoxSqlDialect.ReadString(reader["error"]),
                IsTest = BlackBoxSqlDialect.ReadBool(reader["is_test"], false),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                DeliveredUtc = _Sql.ReadDate(reader["delivered_utc"]),
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
