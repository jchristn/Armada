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
    /// Tools of each host, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class HostToolchainMethods : IHostToolchainMethods
    {
        private const string _Table = HostToolchainsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal HostToolchainMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task ReplaceForHostAsync(string hostId, IReadOnlyCollection<HostToolchain> tools, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(hostId)) throw new ArgumentNullException(nameof(hostId));
            ArgumentNullException.ThrowIfNull(tools);
            return _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE host_id = @host_id;", cmd => _Sql.Add(cmd, "@host_id", hostId), token).ConfigureAwait(false);
                foreach (HostToolchain tool in tools)
                {
                    tool.HostId = hostId;
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (host_id, tool, tenant_id, host_name, available, tool_version, message, probed_utc) VALUES (@host_id, @tool, @tenant_id, @host_name, @available, @tool_version, @message, @probed_utc);", cmd => Bind(cmd, tool), token).ConfigureAwait(false);
                }
            }, token);
        }

        /// <inheritdoc />
        public Task<List<HostToolchain>> ListByHostAsync(string hostId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(hostId)) throw new ArgumentNullException(nameof(hostId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE host_id = @host_id ORDER BY tool;", cmd => _Sql.Add(cmd, "@host_id", hostId), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<HostToolchain>> EnumerateAsync(EnumerationQuery query, string? tenantId, bool withAdmiral, string? hostId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            string where = tenantId == null ? "" : " WHERE (tenant_id = @tenant_id" + (withAdmiral ? " OR tenant_id IS NULL" : "") + ")";
            if (!String.IsNullOrEmpty(hostId)) where += (where.Length == 0 ? " WHERE " : " AND ") + "host_id = @host_id";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (!String.IsNullOrEmpty(hostId)) _Sql.Add(cmd, "@host_id", hostId);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<HostToolchain> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY host_name, host_id, tool" + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<HostToolchain>.Create(query, page, total);
        }

        private void Bind(DbCommand cmd, HostToolchain tool)
        {
            _Sql.Add(cmd, "@host_id", tool.HostId);
            _Sql.Add(cmd, "@tool", tool.Tool);
            _Sql.Add(cmd, "@tenant_id", tool.TenantId);
            _Sql.Add(cmd, "@host_name", tool.HostName);
            _Sql.Add(cmd, "@available", tool.Available ? 1 : 0);
            _Sql.Add(cmd, "@tool_version", tool.Version);
            _Sql.Add(cmd, "@message", tool.Message);
            _Sql.AddDate(cmd, "@probed_utc", tool.ProbedUtc);
        }

        private HostToolchain FromReader(DbDataReader reader)
        {
            return new HostToolchain
            {
                HostId = BlackBoxSqlDialect.ReadString(reader["host_id"]) ?? "",
                Tool = BlackBoxSqlDialect.ReadString(reader["tool"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                HostName = BlackBoxSqlDialect.ReadString(reader["host_name"]) ?? "",
                Available = BlackBoxSqlDialect.ReadBool(reader["available"], false),
                Version = BlackBoxSqlDialect.ReadString(reader["tool_version"]),
                Message = BlackBoxSqlDialect.ReadString(reader["message"]),
                ProbedUtc = _Sql.ReadDate(reader["probed_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
