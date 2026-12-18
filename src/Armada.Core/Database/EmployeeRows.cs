namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The rows of an employee (employees and its duty, priority and rung tables), shared by both providers. Stateless and
    /// thread safe.
    /// </summary>
    internal sealed class EmployeeRows
    {
        private const string _Assignments = "user_id = @user_id, scope = @scope, name = @name, title = @title, description = @description, "
            + "parent_employee_id = @parent_employee_id, owner_user_id = @owner_user_id, status = @status, shared = @shared, has_office = @has_office, "
            + "is_built_in = @is_built_in, runtime_kind = @runtime_kind, exposure = @exposure, current_revision_id = @current_revision_id, "
            + "prompt_template_name = @prompt_template_name, default_captain_id = @default_captain_id, priority_availability = @priority_availability, "
            + "priority_exhaustion = @priority_exhaustion, selection_strategy = @selection_strategy, " + StageTimeColumns.Assignments + ", " + ExecutiveTurnColumns.Assignments + ", " + EmployeeContractColumns.Assignments + ", "
            + "change_number = @change_number, last_update_utc = @last_update_utc";

        private const string _Columns = "id, tenant_id, handle, user_id, scope, name, title, description, parent_employee_id, owner_user_id, created_by_employee_id, "
            + "created_by_user_id, status, shared, has_office, is_built_in, runtime_kind, exposure, current_revision_id, prompt_template_name, default_captain_id, "
            + "priority_availability, priority_exhaustion, selection_strategy, " + StageTimeColumns.Columns + ", " + ExecutiveTurnColumns.Columns + ", " + EmployeeContractColumns.Columns + ", change_number, created_utc, last_update_utc";

        private const string _Values = "@id, @tenant_id, @handle, @user_id, @scope, @name, @title, @description, @parent_employee_id, @owner_user_id, @created_by_employee_id, "
            + "@created_by_user_id, @status, @shared, @has_office, @is_built_in, @runtime_kind, @exposure, @current_revision_id, @prompt_template_name, @default_captain_id, "
            + "@priority_availability, @priority_exhaustion, @selection_strategy, " + StageTimeColumns.Values + ", " + ExecutiveTurnColumns.Values + ", " + EmployeeContractColumns.Values + ", @change_number, @created_utc, @last_update_utc";

        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeRows(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        internal async Task InsertAsync(DbConnection conn, DbTransaction tx, Employee employee, CancellationToken token)
        {
            employee.Handle = await FreeHandleAsync(conn, tx, employee, token).ConfigureAwait(false);
            await _Sql.ExecuteAsync(conn, tx, "INSERT INTO employees (" + _Columns + ") VALUES (" + _Values + ");", cmd =>
            {
                Bind(cmd, employee, employee.ChangeNumber);
                _Sql.Add(cmd, "@handle", employee.Handle);
                _Sql.Add(cmd, "@created_by_employee_id", employee.CreatedByEmployeeId);
                _Sql.Add(cmd, "@created_by_user_id", employee.CreatedByUserId);
                _Sql.AddDate(cmd, "@created_utc", employee.CreatedUtc);
            }, token).ConfigureAwait(false);
            await InsertChildrenAsync(conn, tx, employee, token).ConfigureAwait(false);
        }

        // The handle the employee asked for, or the first free one its name suggests. The caller holds the tenant's lock.
        private async Task<string> FreeHandleAsync(DbConnection conn, DbTransaction tx, Employee employee, CancellationToken token)
        {
            string wanted = String.IsNullOrWhiteSpace(employee.Handle) ? EmployeeHandles.FromName(employee.Name) : employee.Handle.Trim();
            if (!EmployeeHandles.IsValid(wanted)) throw new ArgumentException("A handle is " + EmployeeHandles.Shape + ": " + wanted);
            List<string> taken = await _Sql.QueryAsync(conn, tx, "SELECT handle FROM employees WHERE tenant_id = @tenant_id AND (handle = @handle OR handle LIKE @like);", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", employee.TenantId);
                _Sql.Add(cmd, "@handle", wanted);
                _Sql.Add(cmd, "@like", wanted + "-%");
            }, reader => reader["handle"].ToString()!, token).ConfigureAwait(false);
            HashSet<string> set = new HashSet<string>(taken, StringComparer.Ordinal);
            if (!String.IsNullOrWhiteSpace(employee.Handle) && set.Contains(wanted)) throw new DuplicateEntityException("Employee", "handle", wanted, "The handle " + wanted + " is taken in this tenant.");
            return EmployeeHandles.FirstFree(wanted, set);
        }

        /// <summary>
        /// Write an employee over the stored one and raise its change number by one.
        /// </summary>
        internal async Task UpdateAsync(DbConnection conn, DbTransaction tx, Employee employee, CancellationToken token)
        {
            await _Sql.ExecuteAsync(conn, tx, "UPDATE employees SET " + _Assignments + " WHERE id = @id AND tenant_id = @tenant_id;",
                cmd => Bind(cmd, employee, employee.ChangeNumber + 1), token).ConfigureAwait(false);
            foreach (string table in new[] { EmployeesSchema.DutiesTable, EmployeesSchema.PrioritiesTable, EmployeesSchema.RungsTable })
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE employee_id = @employee_id;", cmd => _Sql.Add(cmd, "@employee_id", employee.Id), token).ConfigureAwait(false);
            await InsertChildrenAsync(conn, tx, employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read the employees whose ids a query selects, with their child rows.
        /// </summary>
        /// <param name="conn">Open connection.</param>
        /// <param name="tx">Transaction, or null.</param>
        /// <param name="with">A WITH clause the id query needs, or an empty string.</param>
        /// <param name="idSql">Query that selects the ids.</param>
        /// <param name="orderBy">ORDER BY clause with a leading space, or an empty string.</param>
        /// <param name="bind">Binds the parameters of both.</param>
        /// <param name="token">Cancellation token.</param>
        internal async Task<List<Employee>> ReadAsync(DbConnection conn, DbTransaction? tx, string with, string idSql, string orderBy, Action<DbCommand> bind, CancellationToken token)
        {
            List<Employee> employees = await _Sql.QueryAsync(conn, tx, with + "SELECT * FROM employees WHERE id IN (" + idSql + ")" + orderBy + ";", bind, FromReader, token).ConfigureAwait(false);
            if (employees.Count == 0) return employees;
            Dictionary<string, Employee> byId = employees.ToDictionary(e => e.Id, StringComparer.Ordinal);

            await ReadChildrenAsync(conn, tx, with, idSql, EmployeesSchema.DutiesTable, "duty", bind, reader =>
            {
                if (byId.TryGetValue(reader["employee_id"].ToString()!, out Employee? owner) && Enum.TryParse(reader["duty"].ToString(), out DutyEnum duty)) owner.Duties.Add(duty);
                return true;
            }, token).ConfigureAwait(false);
            await ReadChildrenAsync(conn, tx, with, idSql, EmployeesSchema.PrioritiesTable, "priority_order", bind, reader =>
            {
                if (byId.TryGetValue(reader["employee_id"].ToString()!, out Employee? owner)) owner.CaptainPriorities.Add(MatcherFromReader(reader));
                return true;
            }, token).ConfigureAwait(false);
            await ReadChildrenAsync(conn, tx, with, idSql, EmployeesSchema.RungsTable, "rung_order", bind, reader =>
            {
                if (byId.TryGetValue(reader["employee_id"].ToString()!, out Employee? owner)) owner.Ladder.Add(MatcherFromReader(reader));
                return true;
            }, token).ConfigureAwait(false);
            foreach (Employee employee in employees) employee.Duties.Sort();
            return employees;
        }

        private async Task ReadChildrenAsync(DbConnection conn, DbTransaction? tx, string with, string idSql, string table, string order, Action<DbCommand> bind, Func<DbDataReader, bool> add, CancellationToken token)
        {
            await _Sql.QueryAsync(conn, tx, with + "SELECT * FROM " + table + " WHERE employee_id IN (" + idSql + ") ORDER BY employee_id, " + order + ";", bind, add, token).ConfigureAwait(false);
        }

        private async Task InsertChildrenAsync(DbConnection conn, DbTransaction tx, Employee employee, CancellationToken token)
        {
            foreach (DutyEnum duty in employee.Duties.Distinct())
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO employee_duties (employee_id, duty, tenant_id) VALUES (@employee_id, @duty, @tenant_id);", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", employee.Id);
                    _Sql.Add(cmd, "@duty", duty.ToString());
                    _Sql.Add(cmd, "@tenant_id", employee.TenantId);
                }, token).ConfigureAwait(false);
            }

            await InsertMatchersAsync(conn, tx, employee, EmployeesSchema.PrioritiesTable, "priority_order", employee.CaptainPriorities, token).ConfigureAwait(false);
            await InsertMatchersAsync(conn, tx, employee, EmployeesSchema.RungsTable, "rung_order", employee.Ladder, token).ConfigureAwait(false);
        }

        private async Task InsertMatchersAsync(DbConnection conn, DbTransaction tx, Employee employee, string table, string orderColumn, List<EmployeeCaptainPriority> matchers, CancellationToken token)
        {
            for (int index = 0; index < matchers.Count; index++)
            {
                EmployeeCaptainPriority matcher = matchers[index];
                int order = index;
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + table + " (employee_id, " + orderColumn + ", tenant_id, runtime, model, endpoint, minimum_tier, captain_id, login_id) "
                    + "VALUES (@employee_id, @matcher_order, @tenant_id, @runtime, @model, @endpoint, @minimum_tier, @captain_id, @login_id);", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", employee.Id);
                    _Sql.Add(cmd, "@matcher_order", order);
                    _Sql.Add(cmd, "@tenant_id", employee.TenantId);
                    _Sql.Add(cmd, "@runtime", matcher.Runtime?.ToString());
                    _Sql.Add(cmd, "@model", matcher.Model);
                    _Sql.Add(cmd, "@endpoint", matcher.Endpoint);
                    _Sql.Add(cmd, "@minimum_tier", matcher.MinimumTier?.ToString());
                    _Sql.Add(cmd, "@captain_id", matcher.CaptainId);
                    _Sql.Add(cmd, "@login_id", matcher.LoginId);
                }, token).ConfigureAwait(false);
            }
        }

        private void Bind(DbCommand cmd, Employee employee, long changeNumber)
        {
            _Sql.Add(cmd, "@id", employee.Id);
            _Sql.Add(cmd, "@tenant_id", employee.TenantId);
            _Sql.Add(cmd, "@user_id", employee.UserId);
            _Sql.Add(cmd, "@scope", employee.Scope.ToString());
            _Sql.Add(cmd, "@name", employee.Name);
            _Sql.Add(cmd, "@title", employee.Title);
            _Sql.Add(cmd, "@description", employee.Description);
            _Sql.Add(cmd, "@parent_employee_id", employee.ParentEmployeeId);
            _Sql.Add(cmd, "@owner_user_id", employee.OwnerUserId);
            _Sql.Add(cmd, "@status", employee.Status.ToString());
            _Sql.Add(cmd, "@shared", employee.Shared ? 1 : 0);
            _Sql.Add(cmd, "@has_office", employee.HasOffice ? 1 : 0);
            _Sql.Add(cmd, "@is_built_in", employee.IsBuiltIn ? 1 : 0);
            _Sql.Add(cmd, "@runtime_kind", employee.RuntimeKind.ToString());
            _Sql.Add(cmd, "@exposure", employee.Exposure.ToString());
            _Sql.Add(cmd, "@current_revision_id", employee.CurrentRevisionId);
            _Sql.Add(cmd, "@prompt_template_name", employee.PromptTemplateName);
            _Sql.Add(cmd, "@default_captain_id", employee.DefaultCaptainId);
            _Sql.Add(cmd, "@priority_availability", employee.PriorityAvailability.ToString());
            _Sql.Add(cmd, "@priority_exhaustion", employee.PriorityExhaustion.ToString());
            _Sql.Add(cmd, "@selection_strategy", employee.SelectionStrategy?.ToString());
            StageTimeColumns.AddParameters(cmd, employee.FirstResponseTimeoutMs, employee.StageBudgetMinutes, employee.OverrunAction);
            ExecutiveTurnColumns.AddParameters(_Sql, cmd, employee.TurnSettings);
            EmployeeContractColumns.AddParameters(_Sql, cmd, employee);
            _Sql.Add(cmd, "@change_number", changeNumber);
            _Sql.AddDate(cmd, "@last_update_utc", employee.LastUpdateUtc);
        }

        private Employee FromReader(DbDataReader reader)
        {
            Employee employee = new Employee();
            employee.Id = reader["id"].ToString()!;
            employee.TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]);
            employee.Handle = BlackBoxSqlDialect.ReadString(reader["handle"]);
            if (Enum.TryParse(BlackBoxSqlDialect.ReadString(reader["cli_permission_policy"]), true, out CliPermissionPolicyEnum policy)) employee.CliPermissionPolicy = policy;
            employee.UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]);
            employee.Scope = BlackBoxSqlDialect.ReadEnum(reader["scope"], ScopeEnum.TenantWide);
            employee.Name = reader["name"].ToString()!;
            employee.Title = BlackBoxSqlDialect.ReadString(reader["title"]);
            employee.Description = BlackBoxSqlDialect.ReadString(reader["description"]);
            employee.ParentEmployeeId = BlackBoxSqlDialect.ReadString(reader["parent_employee_id"]);
            employee.OwnerUserId = BlackBoxSqlDialect.ReadString(reader["owner_user_id"]);
            employee.CreatedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["created_by_employee_id"]);
            employee.CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]);
            employee.Status = BlackBoxSqlDialect.ReadEnum(reader["status"], EmployeeStatusEnum.Active);
            employee.Shared = BlackBoxSqlDialect.ReadBool(reader["shared"], false);
            employee.HasOffice = BlackBoxSqlDialect.ReadBool(reader["has_office"], false);
            employee.IsBuiltIn = BlackBoxSqlDialect.ReadBool(reader["is_built_in"], false);
            employee.RuntimeKind = BlackBoxSqlDialect.ReadEnum(reader["runtime_kind"], EmployeeRuntimeKindEnum.Local);
            employee.Exposure = BlackBoxSqlDialect.ReadEnum(reader["exposure"], EmployeeExposureEnum.None);
            employee.CurrentRevisionId = BlackBoxSqlDialect.ReadString(reader["current_revision_id"]);
            employee.PromptTemplateName = reader["prompt_template_name"].ToString()!;
            employee.DefaultCaptainId = BlackBoxSqlDialect.ReadString(reader["default_captain_id"]);
            employee.PriorityAvailability = BlackBoxSqlDialect.ReadEnum(reader["priority_availability"], EmployeePriorityAvailabilityEnum.FallThrough);
            employee.PriorityExhaustion = BlackBoxSqlDialect.ReadEnum(reader["priority_exhaustion"], EmployeePriorityExhaustionEnum.Wait);
            employee.SelectionStrategy = BlackBoxSqlDialect.ReadNullableEnum<CaptainSelectionStrategyEnum>(reader["selection_strategy"]);
            StageTimeColumns.ReadEmployee(reader, employee);
            employee.TurnSettings = ExecutiveTurnColumns.Read(reader);
            EmployeeContractColumns.Read(reader, employee);
            employee.ChangeNumber = BlackBoxSqlDialect.ReadLong(reader["change_number"], 0);
            employee.CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? employee.CreatedUtc;
            employee.LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? employee.LastUpdateUtc;
            return employee;
        }

        private static EmployeeCaptainPriority MatcherFromReader(DbDataReader reader)
        {
            return new EmployeeCaptainPriority
            {
                Runtime = BlackBoxSqlDialect.ReadNullableEnum<AgentRuntimeEnum>(reader["runtime"]),
                Model = BlackBoxSqlDialect.ReadString(reader["model"]),
                Endpoint = BlackBoxSqlDialect.ReadString(reader["endpoint"]),
                MinimumTier = BlackBoxSqlDialect.ReadNullableEnum<CaptainTierEnum>(reader["minimum_tier"]),
                CaptainId = BlackBoxSqlDialect.ReadString(reader["captain_id"]),
                LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"])
            };
        }
    }
}
