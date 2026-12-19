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
    /// Notification endpoints, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class NotificationEndpointMethods : INotificationEndpointMethods
    {
        private const string _Table = NotificationEndpointsSchema.EndpointsTable;
        private const string _Events = NotificationEndpointsSchema.EventsTable;
        private const string _Columns = "id, tenant_id, name, url, min_severity, secret_id, credential_secret_id, cooldown_seconds, active, created_by_user_id, created_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal NotificationEndpointMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<NotificationEndpoint> CreateAsync(NotificationEndpoint endpoint, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES (@id, @tenant, @name, @url, @severity, @secret, @credential, @cooldown, @active, @by, @created, @updated);", cmd => Bind(cmd, endpoint), token).ConfigureAwait(false);
                await WriteEventsAsync(conn, tx, endpoint, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return endpoint;
        }

        /// <inheritdoc />
        public async Task<NotificationEndpoint?> ReadAsync(string? tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            List<NotificationEndpoint> found = await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @id" + (tenantId == null ? "" : " AND tenant_id = @tenant") + ";", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                if (tenantId != null) _Sql.Add(cmd, "@tenant", tenantId);
            }, Map, token).ConfigureAwait(false);
            await FillEventsAsync(found, token).ConfigureAwait(false);
            return found.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<NotificationEndpoint> UpdateAsync(NotificationEndpoint endpoint, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            endpoint.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET name = @name, url = @url, min_severity = @severity, secret_id = @secret, credential_secret_id = @credential, cooldown_seconds = @cooldown, active = @active, last_update_utc = @updated WHERE id = @id;", cmd => Bind(cmd, endpoint), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Events + " WHERE endpoint_id = @id;", cmd => _Sql.Add(cmd, "@id", endpoint.Id), token).ConfigureAwait(false);
                await WriteEventsAsync(conn, tx, endpoint, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return endpoint;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return false;
            int deleted = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Events + " WHERE endpoint_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + NotificationEndpointsSchema.DeliveriesTable + " WHERE endpoint_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<NotificationEndpoint>> EnumerateAsync(string? tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<NotificationEndpoint> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, Map, token).ConfigureAwait(false);
            await FillEventsAsync(page, token).ConfigureAwait(false);
            return EnumerationResult<NotificationEndpoint>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<List<NotificationEndpoint>> EnumerateSubscribedAsync(string tenantId, string eventName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId) || String.IsNullOrEmpty(eventName)) return new List<NotificationEndpoint>();
            List<NotificationEndpoint> found = await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE tenant_id = @tenant AND active = 1"
                + " AND id IN (SELECT endpoint_id FROM " + _Events + " WHERE event_name = @event OR event_name = '*') ORDER BY created_utc, id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant", tenantId);
                    _Sql.Add(cmd, "@event", eventName);
                }, Map, token).ConfigureAwait(false);
            await FillEventsAsync(found, token).ConfigureAwait(false);
            return found;
        }

        private async Task WriteEventsAsync(DbConnection conn, DbTransaction tx, NotificationEndpoint endpoint, CancellationToken token)
        {
            foreach (string name in endpoint.Events.Distinct(StringComparer.Ordinal))
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Events + " (endpoint_id, event_name) VALUES (@id, @event);", cmd =>
                {
                    _Sql.Add(cmd, "@id", endpoint.Id);
                    _Sql.Add(cmd, "@event", name);
                }, token).ConfigureAwait(false);
            }
        }

        private async Task FillEventsAsync(List<NotificationEndpoint> endpoints, CancellationToken token)
        {
            foreach (NotificationEndpoint endpoint in endpoints)
            {
                endpoint.Events = await _Sql.QueryAsync("SELECT event_name FROM " + _Events + " WHERE endpoint_id = @id ORDER BY event_name;", cmd => _Sql.Add(cmd, "@id", endpoint.Id),
                    reader => Convert.ToString(reader[0], CultureInfo.InvariantCulture)!, token).ConfigureAwait(false);
            }
        }

        private void Bind(DbCommand cmd, NotificationEndpoint endpoint)
        {
            _Sql.Add(cmd, "@id", endpoint.Id);
            _Sql.Add(cmd, "@tenant", endpoint.TenantId);
            _Sql.Add(cmd, "@name", endpoint.Name);
            _Sql.Add(cmd, "@url", endpoint.Url);
            _Sql.Add(cmd, "@severity", endpoint.MinSeverity.ToString());
            _Sql.Add(cmd, "@secret", endpoint.SigningSecretId);
            _Sql.Add(cmd, "@credential", endpoint.CredentialSecretId);
            _Sql.Add(cmd, "@cooldown", endpoint.CooldownSeconds);
            _Sql.Add(cmd, "@active", endpoint.Active ? 1 : 0);
            _Sql.Add(cmd, "@by", endpoint.CreatedByUserId);
            _Sql.AddDate(cmd, "@created", endpoint.CreatedUtc);
            _Sql.AddDate(cmd, "@updated", endpoint.LastUpdateUtc);
        }

        private NotificationEndpoint Map(DbDataReader reader)
        {
            return new NotificationEndpoint
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? String.Empty,
                Url = BlackBoxSqlDialect.ReadString(reader["url"]) ?? String.Empty,
                MinSeverity = BlackBoxSqlDialect.ReadEnum(reader["min_severity"], NotificationEventSeverityEnum.Info),
                SigningSecretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]),
                CredentialSecretId = BlackBoxSqlDialect.ReadString(reader["credential_secret_id"]),
                CooldownSeconds = BlackBoxSqlDialect.ReadNullableInt(reader["cooldown_seconds"]) ?? 300,
                Active = BlackBoxSqlDialect.ReadBool(reader["active"], true),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
