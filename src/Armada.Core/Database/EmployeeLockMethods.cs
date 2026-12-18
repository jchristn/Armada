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
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Retune locks and evaluation set approvals on both providers. Thread safe.
    /// </summary>
    public sealed class EmployeeLockMethods : IEmployeeLockMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        public EmployeeLockMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task ReplaceAsync(string tenantId, string employeeId, IReadOnlyList<EmployeeLock> locks, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (locks == null) throw new ArgumentNullException(nameof(locks));
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + RetuneLimitsSchema.LocksTable + " WHERE employee_id = @employee_id AND tenant_id = @tenant_id;", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", employeeId);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                }, token).ConfigureAwait(false);
                foreach (EmployeeLock item in locks.GroupBy(l => l.Field, StringComparer.Ordinal).Select(g => g.First()))
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + RetuneLimitsSchema.LocksTable + " (employee_id, field, tenant_id, locked_by_user_id, reason, created_utc) "
                        + "VALUES (@employee_id, @field, @tenant_id, @locked_by_user_id, @reason, @created_utc);", cmd =>
                        {
                            _Sql.Add(cmd, "@employee_id", employeeId);
                            _Sql.Add(cmd, "@field", item.Field);
                            _Sql.Add(cmd, "@tenant_id", tenantId);
                            _Sql.Add(cmd, "@locked_by_user_id", item.LockedByUserId);
                            _Sql.Add(cmd, "@reason", item.Reason);
                            _Sql.AddDate(cmd, "@created_utc", item.CreatedUtc);
                        }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<List<EmployeeLock>> EnumerateAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.QueryAsync("SELECT * FROM " + RetuneLimitsSchema.LocksTable + " WHERE employee_id = @employee_id AND tenant_id = @tenant_id ORDER BY field;", cmd =>
            {
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, reader => new EmployeeLock
            {
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                EmployeeId = reader["employee_id"].ToString()!,
                Field = reader["field"].ToString()!,
                LockedByUserId = BlackBoxSqlDialect.ReadString(reader["locked_by_user_id"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
            }, token);
        }

        /// <inheritdoc />
        public async Task<EvaluationSetApproval> ApproveAsync(EvaluationSetApproval approval, CancellationToken token = default)
        {
            if (approval == null) throw new ArgumentNullException(nameof(approval));
            if (String.IsNullOrEmpty(approval.TenantId)) throw new ArgumentException("An approval needs a tenant.", nameof(approval));
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + RetuneLimitsSchema.ApprovalsTable + " WHERE tenant_id = @tenant_id AND pack_id = @pack_id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", approval.TenantId);
                    _Sql.Add(cmd, "@pack_id", approval.PackId);
                }, token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + RetuneLimitsSchema.ApprovalsTable + " (tenant_id, pack_id, approved_by_user_id, author_employee_id, reason, created_utc) "
                    + "VALUES (@tenant_id, @pack_id, @approved_by_user_id, @author_employee_id, @reason, @created_utc);", cmd =>
                    {
                        _Sql.Add(cmd, "@tenant_id", approval.TenantId);
                        _Sql.Add(cmd, "@pack_id", approval.PackId);
                        _Sql.Add(cmd, "@approved_by_user_id", approval.ApprovedByUserId);
                        _Sql.Add(cmd, "@author_employee_id", approval.AuthorEmployeeId);
                        _Sql.Add(cmd, "@reason", approval.Reason);
                        _Sql.AddDate(cmd, "@created_utc", approval.CreatedUtc);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return approval;
        }

        /// <inheritdoc />
        public async Task<bool> WithdrawApprovalAsync(string tenantId, string packId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(packId)) throw new ArgumentNullException(nameof(packId));
            int written = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                written = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + RetuneLimitsSchema.ApprovalsTable + " WHERE tenant_id = @tenant_id AND pack_id = @pack_id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@pack_id", packId);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return written > 0;
        }

        /// <inheritdoc />
        public async Task<EvaluationSetApproval?> ReadApprovalAsync(string tenantId, string packId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(packId)) throw new ArgumentNullException(nameof(packId));
            List<EvaluationSetApproval> rows = await _Sql.QueryAsync("SELECT * FROM " + RetuneLimitsSchema.ApprovalsTable + " WHERE tenant_id = @tenant_id AND pack_id = @pack_id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@pack_id", packId);
            }, ApprovalFromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<EvaluationSetApproval>> EnumerateApprovalsAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + RetuneLimitsSchema.ApprovalsTable + " WHERE tenant_id = @tenant_id ORDER BY created_utc DESC LIMIT " + CollectionLimits.MaxPageSize + ";",
                cmd => _Sql.Add(cmd, "@tenant_id", tenantId), ApprovalFromReader, token);
        }

        private EvaluationSetApproval ApprovalFromReader(DbDataReader reader)
        {
            return new EvaluationSetApproval
            {
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                PackId = reader["pack_id"].ToString()!,
                ApprovedByUserId = BlackBoxSqlDialect.ReadString(reader["approved_by_user_id"]),
                AuthorEmployeeId = BlackBoxSqlDialect.ReadString(reader["author_employee_id"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
