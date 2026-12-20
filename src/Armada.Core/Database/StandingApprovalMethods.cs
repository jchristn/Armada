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
    /// Standing approvals of commands on hosts, on both providers. Thread safe.
    /// </summary>
    public sealed class StandingApprovalMethods : IStandingApprovalMethods
    {
        private const string _Table = StandingApprovalsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        public StandingApprovalMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task<List<StandingApproval>> EnumerateAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id ORDER BY created_utc DESC, id DESC;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<StandingApproval>> EnumerateActiveAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND revoked_utc IS NULL ORDER BY created_utc, id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<StandingApproval?> ReadAsync(string tenantId, string id, CancellationToken token = default)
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
        public async Task<StandingApproval> CreateAsync(StandingApproval approval, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approval);
            if (String.IsNullOrEmpty(approval.TenantId)) throw new ArgumentException("TenantId is required.", nameof(approval));
            if (String.IsNullOrEmpty(approval.GrantedByUserId)) throw new ArgumentException("GrantedByUserId is required.", nameof(approval));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) =>
                _Sql.ExecuteAsync(conn, tx,
                    "INSERT INTO " + _Table + " (id, tenant_id, scope, employee_id, covers_store_command, covers_check_command, covers_fleet_action_command, reason, granted_by_user_id, granted_by_server_admin, created_utc, revoked_utc, revoked_by_user_id, last_used_utc, use_count) "
                    + "VALUES (@id, @tenant_id, @scope, @employee_id, @store, @check, @fleet, @reason, @granted_by, @server_admin, @created, NULL, NULL, NULL, 0);", cmd =>
                    {
                        _Sql.Add(cmd, "@id", approval.Id);
                        _Sql.Add(cmd, "@tenant_id", approval.TenantId);
                        _Sql.Add(cmd, "@scope", approval.Scope.ToString());
                        _Sql.Add(cmd, "@employee_id", approval.EmployeeId);
                        _Sql.Add(cmd, "@store", Flag(approval, HostCommandActKindEnum.StoreCommand));
                        _Sql.Add(cmd, "@check", Flag(approval, HostCommandActKindEnum.CheckCommand));
                        _Sql.Add(cmd, "@fleet", Flag(approval, HostCommandActKindEnum.FleetActionCommand));
                        _Sql.Add(cmd, "@reason", approval.Reason);
                        _Sql.Add(cmd, "@granted_by", approval.GrantedByUserId);
                        _Sql.Add(cmd, "@server_admin", approval.GrantedByServerAdmin ? 1 : 0);
                        _Sql.AddDate(cmd, "@created", approval.CreatedUtc);
                    }, token), token).ConfigureAwait(false);
            return approval;
        }

        /// <inheritdoc />
        public async Task<bool> RevokeAsync(string tenantId, string id, string? userId, DateTime revokedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET revoked_utc = @now, revoked_by_user_id = @user_id WHERE tenant_id = @tenant_id AND id = @id AND revoked_utc IS NULL;", cmd =>
                {
                    _Sql.AddDate(cmd, "@now", revokedUtc);
                    _Sql.Add(cmd, "@user_id", userId);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public Task MarkUsedAsync(string tenantId, string id, DateTime usedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) =>
                _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_used_utc = @now, use_count = use_count + 1 WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
                {
                    _Sql.AddDate(cmd, "@now", usedUtc);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token), token);
        }

        private static int Flag(StandingApproval approval, HostCommandActKindEnum kind)
        {
            return approval.Acts.Contains(kind) ? 1 : 0;
        }

        private StandingApproval FromReader(DbDataReader reader)
        {
            StandingApproval approval = new StandingApproval
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Scope = BlackBoxSqlDialect.ReadEnum(reader["scope"], StandingApprovalScopeEnum.Employee),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                GrantedByUserId = BlackBoxSqlDialect.ReadString(reader["granted_by_user_id"]),
                GrantedByServerAdmin = BlackBoxSqlDialect.ReadBool(reader["granted_by_server_admin"], false),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                RevokedUtc = _Sql.ReadDate(reader["revoked_utc"]),
                RevokedByUserId = BlackBoxSqlDialect.ReadString(reader["revoked_by_user_id"]),
                LastUsedUtc = _Sql.ReadDate(reader["last_used_utc"]),
                UseCount = (int)BlackBoxSqlDialect.ReadLong(reader["use_count"], 0)
            };
            if (BlackBoxSqlDialect.ReadBool(reader["covers_store_command"], false)) approval.Acts.Add(HostCommandActKindEnum.StoreCommand);
            if (BlackBoxSqlDialect.ReadBool(reader["covers_check_command"], false)) approval.Acts.Add(HostCommandActKindEnum.CheckCommand);
            if (BlackBoxSqlDialect.ReadBool(reader["covers_fleet_action_command"], false)) approval.Acts.Add(HostCommandActKindEnum.FleetActionCommand);
            return approval;
        }
    }
}
