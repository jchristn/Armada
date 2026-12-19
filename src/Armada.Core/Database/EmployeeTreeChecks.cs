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
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Checks a place in the organization tree inside the transaction that writes it, shared by both providers. The caller
    /// holds the tenant's write lock. Both walks end on a tree that already holds a cycle. Stateless and thread safe.
    /// </summary>
    internal sealed class EmployeeTreeChecks
    {
        /// <summary>
        /// WITH clause naming "chain": an employee (@chain_id) and everyone above it in @tenant_id.
        /// </summary>
        internal const string ChainSql = "WITH RECURSIVE chain(id) AS (SELECT id FROM employees WHERE id = @chain_id AND tenant_id = @tenant_id "
            + "UNION SELECT p.id FROM employees p JOIN employees e ON e.parent_employee_id = p.id JOIN chain c ON c.id = e.id WHERE p.tenant_id = @tenant_id) ";

        /// <summary>
        /// WITH clause naming "below": an employee (@top_id) and everyone below it in @tenant_id. CROSS JOIN makes SQLite read
        /// the reports of each employee found through the index of tenant and manager. On its own it read the whole tenant each time.
        /// </summary>
        internal const string BelowSql = "WITH RECURSIVE below(id) AS (SELECT id FROM employees WHERE id = @top_id AND tenant_id = @tenant_id "
            + "UNION SELECT e.id FROM below b CROSS JOIN employees e WHERE e.parent_employee_id = b.id AND e.tenant_id = @tenant_id) ";

        // Deeper than any tree a person would build. It ends the walk when the stored tree holds a cycle.
        private const int _MaxWalk = 1000;

        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeTreeChecks(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <summary>
        /// Throw when an employee cannot report to a manager.
        /// </summary>
        internal async Task RequirePlaceAsync(DbConnection conn, DbTransaction tx, string tenantId, string employeeId, string managerId, int? maxDepth, CancellationToken token)
        {
            await RequireManagerAsync(conn, tx, tenantId, managerId, token).ConfigureAwait(false);
            await RequireRoomAsync(conn, tx, tenantId, managerId, employeeId, 1, token).ConfigureAwait(false);
            List<string> chain = await ChainAsync(conn, tx, tenantId, managerId, token).ConfigureAwait(false);
            if (chain.Contains(employeeId, StringComparer.Ordinal))
                throw new OrganizationTreeException(OrganizationTreeRefusalEnum.Cycle, "An employee cannot report to itself or to someone below it.");
            if (!maxDepth.HasValue) return;
            long deepest = chain.Count + await HeightAsync(conn, tx, tenantId, employeeId, token).ConfigureAwait(false);
            if (deepest > maxDepth.Value)
                throw new OrganizationTreeException(OrganizationTreeRefusalEnum.TooDeep,
                    "The organization may be " + maxDepth.Value.ToString(CultureInfo.InvariantCulture) + " levels deep below its root, and this change would make it "
                    + deepest.ToString(CultureInfo.InvariantCulture) + ".");
        }

        /// <summary>
        /// Throw when a manager is not an employee of the tenant or is retired.
        /// </summary>
        internal async Task RequireManagerAsync(DbConnection conn, DbTransaction tx, string tenantId, string managerId, CancellationToken token)
        {
            List<EmployeeStatusEnum> status = await _Sql.QueryAsync(conn, tx, "SELECT status FROM employees WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
            {
                _Sql.Add(cmd, "@id", managerId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, reader => BlackBoxSqlDialect.ReadEnum(reader["status"], EmployeeStatusEnum.Active), token).ConfigureAwait(false);
            if (status.Count == 0) throw new OrganizationTreeException(OrganizationTreeRefusalEnum.ManagerNotFound, "Employee " + managerId + " was not found in this tenant.");
            if (status[0] == EmployeeStatusEnum.Retired) throw new OrganizationTreeException(OrganizationTreeRefusalEnum.ManagerRetired, "Employee " + managerId + " is retired and cannot manage anyone.");
        }

        /// <summary>
        /// Throw when a manager would have too many direct reports once <paramref name="adding"/> more joined and
        /// <paramref name="leavingId"/> no longer counted.
        /// </summary>
        internal async Task RequireRoomAsync(DbConnection conn, DbTransaction tx, string tenantId, string managerId, string leavingId, int adding, CancellationToken token)
        {
            long reports = await _Sql.ScalarLongAsync(conn, tx,
                "SELECT COUNT(*) FROM employees WHERE parent_employee_id = @parent_id AND tenant_id = @tenant_id AND status <> 'Retired' AND id <> @leaving_id;", cmd =>
                {
                    _Sql.Add(cmd, "@parent_id", managerId);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@leaving_id", leavingId);
                }, token).ConfigureAwait(false);
            if (reports + adding > CollectionLimits.MaxDirectReports)
                throw new OrganizationTreeException(OrganizationTreeRefusalEnum.TooManyReports,
                    "One manager may have " + CollectionLimits.MaxDirectReports.ToString(CultureInfo.InvariantCulture) + " direct reports.");
        }

        /// <summary>
        /// The ids of an employee and everyone above it.
        /// </summary>
        internal Task<List<string>> ChainAsync(DbConnection conn, DbTransaction tx, string tenantId, string employeeId, CancellationToken token)
        {
            return _Sql.QueryAsync(conn, tx, ChainSql + "SELECT id FROM chain;", cmd =>
            {
                _Sql.Add(cmd, "@chain_id", employeeId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, reader => reader["id"].ToString()!, token);
        }

        // Levels below an employee, not counting retired employees. 0 for one that is not stored yet.
        private Task<long> HeightAsync(DbConnection conn, DbTransaction tx, string tenantId, string employeeId, CancellationToken token)
        {
            return _Sql.ScalarLongAsync(conn, tx,
                "WITH RECURSIVE levels(id, level) AS (SELECT id, 0 FROM employees WHERE id = @top_id AND tenant_id = @tenant_id "
                + "UNION ALL SELECT e.id, l.level + 1 FROM levels l CROSS JOIN employees e "
                + "WHERE e.parent_employee_id = l.id AND e.tenant_id = @tenant_id AND e.status <> 'Retired' AND l.level < " + _MaxWalk.ToString(CultureInfo.InvariantCulture) + ") SELECT MAX(level) FROM levels;", cmd =>
                {
                    _Sql.Add(cmd, "@top_id", employeeId);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                }, token);
        }
    }
}
