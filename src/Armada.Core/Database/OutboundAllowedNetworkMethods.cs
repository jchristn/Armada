namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Models;

    /// <summary>
    /// The private networks a tenant allows, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class OutboundAllowedNetworkMethods : IOutboundAllowedNetworkMethods
    {
        private const string _Table = VaultAccessSchema.AllowedNetworksTable;
        private readonly BlackBoxSqlDialect _Sql;

        internal OutboundAllowedNetworkMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task<List<OutboundAllowedNetwork>> EnumerateAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id ORDER BY network;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        /// <inheritdoc />
        public async Task ReplaceAsync(string tenantId, List<OutboundAllowedNetwork> networks, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            ArgumentNullException.ThrowIfNull(networks);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE tenant_id = @tenant_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), token).ConfigureAwait(false);
                foreach (OutboundAllowedNetwork network in networks)
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (tenant_id, network, reason, added_by_user_id, created_utc) VALUES (@tenant_id, @network, @reason, @added_by_user_id, @created_utc);", cmd =>
                    {
                        _Sql.Add(cmd, "@tenant_id", tenantId);
                        _Sql.Add(cmd, "@network", network.Network);
                        _Sql.Add(cmd, "@reason", network.Reason);
                        _Sql.Add(cmd, "@added_by_user_id", network.AddedByUserId);
                        _Sql.AddDate(cmd, "@created_utc", network.CreatedUtc);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
        }

        private OutboundAllowedNetwork FromReader(DbDataReader reader)
        {
            return new OutboundAllowedNetwork
            {
                TenantId = reader["tenant_id"].ToString()!,
                Network = reader["network"].ToString()!,
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                AddedByUserId = BlackBoxSqlDialect.ReadString(reader["added_by_user_id"]) ?? "",
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
