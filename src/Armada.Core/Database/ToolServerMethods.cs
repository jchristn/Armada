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

    /// <summary>
    /// Registered tool servers, the same SQL for both providers. Lists are stored as JSON text. Thread safe.
    /// </summary>
    internal sealed class ToolServerMethods : IToolServerMethods
    {
        private const string _Table = ToolServersSchema.Table;
        private const string _Columns = "id, tenant_id, name, description, transport, command, arguments, url, environment, headers, allowed_tools, hosts, effect_class, health, health_message, probed_tools, last_probe_utc, created_by_user_id, created_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal ToolServerMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ToolServer> CreateAsync(ToolServer server, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(server);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES ("
                + String.Join(", ", _Columns.Split(", ").Select(c => "@" + c)) + ");", cmd => Bind(cmd, server), token), token).ConfigureAwait(false);
            return server;
        }

        /// <inheritdoc />
        public async Task<ToolServer> UpdateAsync(ToolServer server, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(server);
            server.LastUpdateUtc = UtcClock.NowToMicroseconds();
            string set = String.Join(", ", _Columns.Split(", ").Where(c => c != "id" && c != "tenant_id" && c != "created_utc" && c != "created_by_user_id").Select(c => c + " = @" + c));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET " + set
                + " WHERE id = @id AND tenant_id = @tenant_id;", cmd => Bind(cmd, server), token), token).ConfigureAwait(false);
            return server;
        }

        /// <inheritdoc />
        public async Task<ToolServer?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ToolServer?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND name = @name;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", name);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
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
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + EmployeeToolGrantsSchema.Table + " WHERE tenant_id = @tenant_id AND tool_server_id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ToolServer>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            if (!String.IsNullOrWhiteSpace(query.Status)) conditions.Add("health = @health");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
                if (!String.IsNullOrWhiteSpace(query.Status)) _Sql.Add(cmd, "@health", query.Status!.Trim());
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<ToolServer> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<ToolServer>.Create(query, page, total);
        }

        private void Bind(DbCommand cmd, ToolServer server)
        {
            _Sql.Add(cmd, "@id", server.Id);
            _Sql.Add(cmd, "@tenant_id", server.TenantId);
            _Sql.Add(cmd, "@name", server.Name);
            _Sql.Add(cmd, "@description", server.Description);
            _Sql.Add(cmd, "@transport", server.Transport.ToString());
            _Sql.Add(cmd, "@command", server.Command);
            _Sql.Add(cmd, "@arguments", JsonSerializer.Serialize(server.Arguments));
            _Sql.Add(cmd, "@url", server.Url);
            _Sql.Add(cmd, "@environment", JsonSerializer.Serialize(server.Environment));
            _Sql.Add(cmd, "@headers", JsonSerializer.Serialize(server.Headers));
            _Sql.Add(cmd, "@allowed_tools", JsonSerializer.Serialize(server.AllowedTools));
            _Sql.Add(cmd, "@hosts", JsonSerializer.Serialize(server.Hosts));
            _Sql.Add(cmd, "@effect_class", server.EffectClass.ToString());
            _Sql.Add(cmd, "@health", server.Health.ToString());
            _Sql.Add(cmd, "@health_message", server.HealthMessage);
            _Sql.Add(cmd, "@probed_tools", JsonSerializer.Serialize(server.ProbedTools));
            _Sql.AddDate(cmd, "@last_probe_utc", server.LastProbeUtc);
            _Sql.Add(cmd, "@created_by_user_id", server.CreatedByUserId);
            _Sql.AddDate(cmd, "@created_utc", server.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", server.LastUpdateUtc);
        }

        private ToolServer FromReader(DbDataReader reader)
        {
            return new ToolServer
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? "",
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                Transport = BlackBoxSqlDialect.ReadEnum(reader["transport"], ToolServerTransportEnum.Stdio),
                Command = BlackBoxSqlDialect.ReadString(reader["command"]),
                Arguments = List<string>(reader["arguments"]),
                Url = BlackBoxSqlDialect.ReadString(reader["url"]),
                Environment = List<ToolServerSecretReference>(reader["environment"]),
                Headers = List<ToolServerSecretReference>(reader["headers"]),
                AllowedTools = List<string>(reader["allowed_tools"]),
                Hosts = List<string>(reader["hosts"]),
                EffectClass = BlackBoxSqlDialect.ReadEnum(reader["effect_class"], ToolServerEffectClassEnum.Outward),
                Health = BlackBoxSqlDialect.ReadEnum(reader["health"], ToolServerHealthEnum.Unknown),
                HealthMessage = BlackBoxSqlDialect.ReadString(reader["health_message"]),
                ProbedTools = List<string>(reader["probed_tools"]),
                LastProbeUtc = _Sql.ReadDate(reader["last_probe_utc"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }

        private static List<T> List<T>(object? value)
        {
            string? json = BlackBoxSqlDialect.ReadString(value);
            if (String.IsNullOrWhiteSpace(json)) return new List<T>();
            try
            {
                return JsonSerializer.Deserialize<List<T>>(json) ?? new List<T>();
            }
            catch (JsonException)
            {
                return new List<T>();
            }
        }
    }
}
