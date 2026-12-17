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
    /// Employee revision reads shared by both providers. Thread-safe.
    /// </summary>
    public abstract class EmployeeRevisionMethodsBase : IEmployeeRevisionMethods
    {
        private readonly BlackBoxSqlDialect _Sql;
        private readonly EmployeeRevisionRows _Rows;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected EmployeeRevisionMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
            _Rows = new EmployeeRevisionRows(sql);
        }

        /// <inheritdoc />
        public async Task<EmployeeRevision?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<EmployeeRevision> rows = await _Sql.QueryAsync("SELECT * FROM employee_revisions WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, _Rows.FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EmployeeRevision?> ReadByNumberAsync(string tenantId, string employeeId, int number, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            List<EmployeeRevision> rows = await _Sql.QueryAsync(
                "SELECT * FROM employee_revisions WHERE employee_id = @employee_id AND revision_number = @revision_number AND tenant_id = @tenant_id;", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", employeeId);
                    _Sql.Add(cmd, "@revision_number", number);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                }, _Rows.FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<EmployeeRevision>> EnumerateAsync(string tenantId, string employeeId, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(tenantId, employeeId);
            string where = " WHERE employee_id = @employee_id AND tenant_id = @tenant_id";
            if (query.CreatedAfter.HasValue) where += " AND created_utc > @created_after";
            if (query.CreatedBefore.HasValue) where += " AND created_utc < @created_before";
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM employee_revisions" + where + ";", bind, token).ConfigureAwait(false);
            List<EmployeeRevision> page = await _Sql.QueryAsync(
                "SELECT * FROM employee_revisions" + where + " ORDER BY revision_number " + (query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC") + _Sql.Page(query.Offset, query.Limit) + ";",
                bind, _Rows.FromReader, token).ConfigureAwait(false);
            return EnumerationResult<EmployeeRevision>.Create(query, page, total);
        }
    }
}
