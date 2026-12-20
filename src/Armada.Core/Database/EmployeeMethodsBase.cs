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
    using Armada.Core.Services;

    /// <summary>
    /// Employee persistence shared by both providers. Thread-safe.
    /// </summary>
    public abstract class EmployeeMethodsBase : IEmployeeMethods
    {
        #region Private-Members

        private readonly BlackBoxSqlDialect _Sql;
        private readonly EmployeeRows _Rows;
        private readonly EmployeeRevisionRows _Revisions;
        private readonly EmployeeTreeChecks _Tree;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected EmployeeMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
            _Rows = new EmployeeRows(sql);
            _Revisions = new EmployeeRevisionRows(sql);
            _Tree = new EmployeeTreeChecks(sql);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<Employee> CreateAsync(Employee employee, EmployeeRevision revision, int? maxDepth, CancellationToken token = default)
        {
            return CreateAsync(employee, revision, Array.Empty<AuthorityItem>(), maxDepth, token);
        }

        /// <inheritdoc />
        public async Task<Employee> CreateAsync(Employee employee, EmployeeRevision revision, IReadOnlyList<AuthorityItem> authority, int? maxDepth, CancellationToken token = default)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            if (revision == null) throw new ArgumentNullException(nameof(revision));
            if (authority == null) throw new ArgumentNullException(nameof(authority));
            string tenantId = RequireTenant(employee);
            if (authority.Any(i => i.TenantId != tenantId || i.EmployeeId != employee.Id)) throw new ArgumentException("An authority item belongs to another employee.", nameof(authority));
            employee.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await LockTenantAsync(conn, tx, tenantId, token).ConfigureAwait(false);
                if (employee.ParentEmployeeId != null)
                    await _Tree.RequirePlaceAsync(conn, tx, tenantId, employee.Id, employee.ParentEmployeeId, maxDepth, token).ConfigureAwait(false);
                await _Revisions.ActivateAsync(conn, tx, revision, token).ConfigureAwait(false);
                employee.CurrentRevisionId = revision.Id;
                await _Rows.InsertAsync(conn, tx, employee, token).ConfigureAwait(false);
                foreach (AuthorityItem item in authority) await AuthorityItemMethods.InsertAsync(_Sql, conn, tx, item, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return employee;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAsync(Employee employee, EmployeeRevision? revision, int? maxDepth, CancellationToken token = default)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            string tenantId = RequireTenant(employee);
            bool written = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await LockTenantAsync(conn, tx, tenantId, token).ConfigureAwait(false);
                Employee? stored = await ReadCurrentAsync(conn, tx, tenantId, employee, token).ConfigureAwait(false);
                if (stored == null) return;
                if (employee.ParentEmployeeId != null && !String.Equals(employee.ParentEmployeeId, stored.ParentEmployeeId, StringComparison.Ordinal))
                    await _Tree.RequirePlaceAsync(conn, tx, tenantId, employee.Id, employee.ParentEmployeeId, maxDepth, token).ConfigureAwait(false);
                if (revision != null)
                {
                    await _Revisions.ActivateAsync(conn, tx, revision, token).ConfigureAwait(false);
                    employee.CurrentRevisionId = revision.Id;
                }

                await WriteAsync(conn, tx, employee, token).ConfigureAwait(false);
                written = true;
            }, token).ConfigureAwait(false);
            if (written) employee.ChangeNumber++;
            return written;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateCliPermissionPolicyAsync(string tenantId, string id, CliPermissionPolicyEnum? policy, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int written = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                written = await _Sql.ExecuteAsync(conn, tx, "UPDATE employees SET cli_permission_policy = @policy, change_number = change_number + 1, last_update_utc = @now WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
                {
                    _Sql.Add(cmd, "@policy", policy?.ToString());
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return written == 1;
        }

        /// <inheritdoc />
        public async Task<bool> RetireAsync(Employee employee, string? successorId, int? maxDepth, CancellationToken token = default)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            string tenantId = RequireTenant(employee);
            bool written = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await LockTenantAsync(conn, tx, tenantId, token).ConfigureAwait(false);
                if (await ReadCurrentAsync(conn, tx, tenantId, employee, token).ConfigureAwait(false) == null) return;
                await MoveReportsAsync(conn, tx, tenantId, employee, successorId, maxDepth, token).ConfigureAwait(false);
                employee.Status = EmployeeStatusEnum.Retired;
                await WriteAsync(conn, tx, employee, token).ConfigureAwait(false);
                written = true;
            }, token).ConfigureAwait(false);
            if (written) employee.ChangeNumber++;
            return written;
        }

        /// <inheritdoc />
        public Task<Employee?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return ReadOneAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), token);
        }

        /// <inheritdoc />
        public Task<Employee?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return ReadOneAsync("id = @id AND tenant_id = @tenant_id", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token);
        }

        /// <inheritdoc />
        public Task<Employee?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            return ReadOneAsync("tenant_id = @tenant_id AND name = @name", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", name);
            }, token);
        }

        /// <inheritdoc />
        public async Task<List<Employee>> EnumerateAsync(ScopedEnumerationFilter filter, EmployeeCriteria? criteria = null, CancellationToken token = default)
        {
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            ScopedEnumerationSqlQuery sql = BuildQuery(new EnumerationQuery(), filter, criteria);
            return await ReadManyAsync("", "SELECT id FROM employees" + sql.Where, " ORDER BY name, id", cmd => Bind(cmd, sql.Parameters), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Employee>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, EmployeeCriteria? criteria = null, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(filter, criteria);
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            ScopedEnumerationSqlQuery sql = BuildQuery(query, filter, criteria);
            using (DbConnection conn = _Sql.CreateConnection())
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await _Sql.ScalarLongAsync(conn, null, "SELECT COUNT(*) FROM employees" + sql.Where + ";", cmd => Bind(cmd, sql.Parameters), token).ConfigureAwait(false);
                List<Employee> page = await _Rows.ReadAsync(conn, null, "", "SELECT id FROM employees" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit), sql.OrderBy,
                    cmd => Bind(cmd, sql.Parameters), token).ConfigureAwait(false);
                return EnumerationResult<Employee>.Create(query, page, total);
            }
        }

        /// <inheritdoc />
        public Task<List<Employee>> EnumerateSubtreeAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return ReadManyAsync(EmployeeTreeChecks.BelowSql, "SELECT id FROM below", "", cmd =>
            {
                _Sql.Add(cmd, "@top_id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<Employee>> EnumerateChainAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return ReadManyAsync(EmployeeTreeChecks.ChainSql, "SELECT id FROM chain", "", cmd =>
            {
                _Sql.Add(cmd, "@chain_id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token);
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, string>> ReadNamesAsync(IReadOnlyCollection<string> ids, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(ids);
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string[] batch in ids.Distinct(StringComparer.Ordinal).Chunk(500))
            {
                List<KeyValuePair<string, string>> rows = await _Sql.QueryAsync("SELECT id, name FROM employees WHERE id IN (" + String.Join(", ", batch.Select((_, i) => "@id" + i)) + ");", cmd =>
                {
                    for (int i = 0; i < batch.Length; i++) _Sql.Add(cmd, "@id" + i, batch[i]);
                }, reader => new KeyValuePair<string, string>(reader["id"].ToString()!, reader["name"].ToString()!), token).ConfigureAwait(false);
                foreach (KeyValuePair<string, string> row in rows) names[row.Key] = row.Value;
            }

            return names;
        }

        /// <inheritdoc />
        public async Task<List<string>> EnumerateTemplateNamesAsync(CancellationToken token = default)
        {
            using (DbConnection conn = _Sql.CreateConnection())
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await _Sql.QueryAsync(conn, null, "SELECT DISTINCT prompt_template_name FROM employees WHERE status <> 'Retired' ORDER BY prompt_template_name;", cmd => { },
                    reader => reader["prompt_template_name"].ToString()!, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public Task<EmployeeCensus> ReadCensusAsync(CancellationToken token = default)
        {
            return EmployeeCensusQuery.ReadAsync(_Sql, token);
        }

        /// <inheritdoc />
        public async Task<List<string>> EnumerateTemplateDriftAsync(string templateName, string contentHash, string afterId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(templateName)) throw new ArgumentNullException(nameof(templateName));
            if (String.IsNullOrEmpty(contentHash)) throw new ArgumentNullException(nameof(contentHash));
            using (DbConnection conn = _Sql.CreateConnection())
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await _Sql.QueryAsync(conn, null,
                    "SELECT e.id FROM employees e LEFT JOIN employee_revisions r ON r.id = e.current_revision_id WHERE e.prompt_template_name = @name AND e.status <> 'Retired' "
                    + "AND e.id > @after_id AND (r.prompt_template_hash IS NULL OR r.prompt_template_hash <> @hash) ORDER BY e.id" + _Sql.Page(0, limit) + ";", cmd =>
                    {
                        _Sql.Add(cmd, "@name", templateName);
                        _Sql.Add(cmd, "@after_id", afterId ?? "");
                        _Sql.Add(cmd, "@hash", contentHash);
                    }, reader => reader["id"].ToString()!, token).ConfigureAwait(false);
            }
        }

        #endregion

        #region Protected-Methods

        /// <summary>
        /// Keep every other writer of the tenant's employees out until the transaction ends, so that two moves cannot make a
        /// cycle together and two revisions cannot take one number.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="transaction">Transaction.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        protected abstract Task LockTenantAsync(DbConnection connection, DbTransaction transaction, string tenantId, CancellationToken token);

        #endregion

        #region Private-Methods

        private static string RequireTenant(Employee employee)
        {
            if (String.IsNullOrEmpty(employee.TenantId)) throw new ArgumentNullException(nameof(employee), "The employee has no tenant id.");
            return employee.TenantId;
        }

        // The stored employee, or null when it is gone or was written since the caller read it.
        private async Task<Employee?> ReadCurrentAsync(DbConnection conn, DbTransaction tx, string tenantId, Employee employee, CancellationToken token)
        {
            Employee? stored = await ReadStoredAsync(conn, tx, tenantId, employee.Id, token).ConfigureAwait(false);
            return stored != null && stored.ChangeNumber == employee.ChangeNumber ? stored : null;
        }

        private async Task<Employee?> ReadStoredAsync(DbConnection conn, DbTransaction tx, string tenantId, string id, CancellationToken token)
        {
            List<Employee> rows = await _Rows.ReadAsync(conn, tx, "", "SELECT id FROM employees WHERE id = @id AND tenant_id = @tenant_id", "", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        private async Task MoveReportsAsync(DbConnection conn, DbTransaction tx, string tenantId, Employee employee, string? successorId, int? maxDepth, CancellationToken token)
        {
            List<Employee> reports = await _Rows.ReadAsync(conn, tx, "",
                "SELECT id FROM employees WHERE parent_employee_id = @parent_id AND tenant_id = @tenant_id AND status <> 'Retired'", " ORDER BY name, id", cmd =>
                {
                    _Sql.Add(cmd, "@parent_id", employee.Id);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                }, token).ConfigureAwait(false);
            string? managerId = successorId ?? employee.ParentEmployeeId;
            if (managerId == null)
            {
                if (reports.Count == 0) return;
                throw new OrganizationTreeException(OrganizationTreeRefusalEnum.SuccessorRequired, employee.Name + " has direct reports and no manager to take them. Name a successor.");
            }

            Employee? promoted = reports.FirstOrDefault(r => String.Equals(r.Id, successorId, StringComparison.Ordinal));
            if (promoted != null)
            {
                promoted.ParentEmployeeId = employee.ParentEmployeeId;
                promoted.OwnerUserId = employee.ParentEmployeeId == null ? employee.OwnerUserId : null;
                await WriteAsync(conn, tx, promoted, token).ConfigureAwait(false);
            }
            else if (successorId != null)
            {
                // Checked against the tree as it stands, where a successor further down still hangs below the employee.
                await _Tree.RequireManagerAsync(conn, tx, tenantId, successorId, token).ConfigureAwait(false);
                List<string> chain = await _Tree.ChainAsync(conn, tx, tenantId, successorId, token).ConfigureAwait(false);
                if (chain.Contains(employee.Id, StringComparer.Ordinal))
                    throw new OrganizationTreeException(OrganizationTreeRefusalEnum.Cycle, "The successor must be a direct report of " + employee.Name + " or stand outside its team.");
            }

            int moving = promoted == null ? reports.Count : reports.Count - 1;
            if (moving > 0) await _Tree.RequireRoomAsync(conn, tx, tenantId, managerId, employee.Id, moving, token).ConfigureAwait(false);
            foreach (Employee report in reports)
            {
                if (ReferenceEquals(report, promoted)) continue;
                // Only a successor elsewhere in the organization can put a report deeper than it was.
                if (successorId != null && promoted == null)
                    await _Tree.RequirePlaceAsync(conn, tx, tenantId, report.Id, managerId, maxDepth, token).ConfigureAwait(false);
                report.ParentEmployeeId = managerId;
                await WriteAsync(conn, tx, report, token).ConfigureAwait(false);
            }
        }

        private Task WriteAsync(DbConnection conn, DbTransaction tx, Employee employee, CancellationToken token)
        {
            employee.LastUpdateUtc = DateTime.UtcNow;
            return _Rows.UpdateAsync(conn, tx, employee, token);
        }

        private async Task<Employee?> ReadOneAsync(string condition, Action<DbCommand> bind, CancellationToken token)
        {
            List<Employee> rows = await ReadManyAsync("", "SELECT id FROM employees WHERE " + condition, "", bind, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        private async Task<List<Employee>> ReadManyAsync(string with, string idSql, string orderBy, Action<DbCommand> bind, CancellationToken token)
        {
            using (DbConnection conn = _Sql.CreateConnection())
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await _Rows.ReadAsync(conn, null, with, idSql, orderBy, bind, token).ConfigureAwait(false);
            }
        }

        private static ScopedEnumerationSqlQuery BuildQuery(EnumerationQuery query, ScopedEnumerationFilter filter, EmployeeCriteria? criteria)
        {
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (criteria != null)
            {
                if (criteria.ParentEmployeeId != null)
                {
                    conditions.Add("parent_employee_id = @parent_employee_id");
                    parameters.Add(new QueryParameter("@parent_employee_id", criteria.ParentEmployeeId));
                }

                if (criteria.RootsOnly) conditions.Add("parent_employee_id IS NULL");

                if (criteria.Duty.HasValue)
                {
                    conditions.Add("id IN (SELECT employee_id FROM employee_duties WHERE duty = @duty)");
                    parameters.Add(new QueryParameter("@duty", criteria.Duty.Value.ToString()));
                }

                if (criteria.Status.HasValue)
                {
                    conditions.Add("status = @status");
                    parameters.Add(new QueryParameter("@status", criteria.Status.Value.ToString()));
                }

                if (criteria.ExcludeRetired) conditions.Add("status <> 'Retired'");
                if (criteria.Shared.HasValue) conditions.Add("shared = " + (criteria.Shared.Value ? "1" : "0"));
                if (criteria.HasOffice.HasValue) conditions.Add("has_office = " + (criteria.HasOffice.Value ? "1" : "0"));
                if (criteria.IsBuiltIn.HasValue) conditions.Add("is_built_in = " + (criteria.IsBuiltIn.Value ? "1" : "0"));
                if (criteria.ConversableByUserId != null)
                {
                    conditions.Add("(owner_user_id IS NULL OR owner_user_id = @conversable_by OR id IN (SELECT employee_id FROM office_members WHERE user_id = @conversable_by))");
                    parameters.Add(new QueryParameter("@conversable_by", criteria.ConversableByUserId));
                }
            }

            ScopedEnumerationSqlQuery result = ScopedEnumerationQueryBuilder.Build(query, filter, true, conditions);
            result.Parameters.AddRange(parameters);
            return result;
        }

        private void Bind(DbCommand cmd, List<QueryParameter> parameters)
        {
            foreach (QueryParameter parameter in parameters)
            {
                if (parameter.Value is DateTime date) _Sql.AddDate(cmd, parameter.Name, date);
                else _Sql.Add(cmd, parameter.Name, parameter.Value);
            }
        }

        #endregion
    }
}
