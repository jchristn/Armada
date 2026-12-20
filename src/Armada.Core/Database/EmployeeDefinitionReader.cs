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
    using Armada.Core.Models;

    /// <summary>
    /// Reads the stored definitions of personas and of employees as they are at migration 162, for the upgrade step and its
    /// verification (AG-1.5). It names its columns, so it keeps working when a later migration changes the tables. Stateless
    /// and thread safe.
    /// </summary>
    internal static class EmployeeDefinitionReader
    {
        private const string _Shared = "id, tenant_id, user_id, scope, name, description, prompt_template_name, is_built_in, default_captain_id, priority_availability, "
            + "priority_exhaustion, selection_strategy, first_response_timeout_ms, stage_budget_minutes, overrun_action";

        /// <summary>
        /// Read every persona as an employee that still carries the persona's id, tenant and name.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The personas, in the order of their ids.</returns>
        internal static async Task<List<Employee>> ReadPersonasAsync(SchemaStepContext context, CancellationToken token = default)
        {
            List<Employee> personas = await context.QueryAsync("SELECT " + _Shared + ", active FROM personas ORDER BY id", reader =>
            {
                Employee employee = FromReader(reader);
                employee.Status = BlackBoxSqlDialect.ReadBool(reader["active"], true) ? EmployeeStatusEnum.Active : EmployeeStatusEnum.Retired;
                employee.Duties.Add(LegacyPersonaDuties.DutyFor(employee.Name, employee.PromptTemplateName));
                return employee;
            }, token).ConfigureAwait(false);
            await ReadMatchersAsync(context, personas, "persona_captain_priorities", "persona_id", "priority_order", e => e.CaptainPriorities, token).ConfigureAwait(false);
            await ReadMatchersAsync(context, personas, "persona_escalation_rungs", "persona_id", "rung_order", e => e.Ladder, token).ConfigureAwait(false);
            return personas;
        }

        /// <summary>
        /// Read every employee with its definition.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employees.</returns>
        internal static async Task<List<Employee>> ReadEmployeesAsync(SchemaStepContext context, CancellationToken token = default)
        {
            List<Employee> employees = await context.QueryAsync("SELECT " + _Shared + ", status FROM employees", reader =>
            {
                Employee employee = FromReader(reader);
                employee.Status = BlackBoxSqlDialect.ReadEnum(reader["status"], EmployeeStatusEnum.Active);
                return employee;
            }, token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = employees.ToDictionary(e => e.Id, StringComparer.Ordinal);
            await context.QueryAsync("SELECT employee_id, duty FROM employee_duties", reader =>
            {
                if (byId.TryGetValue(Text(reader, "employee_id")!, out Employee? employee) && Enum.TryParse(Text(reader, "duty"), out DutyEnum duty)) employee.Duties.Add(duty);
                return true;
            }, token).ConfigureAwait(false);
            await ReadMatchersAsync(context, employees, EmployeesSchema.PrioritiesTable, "employee_id", "priority_order", e => e.CaptainPriorities, token).ConfigureAwait(false);
            await ReadMatchersAsync(context, employees, EmployeesSchema.RungsTable, "employee_id", "rung_order", e => e.Ladder, token).ConfigureAwait(false);
            return employees;
        }

        private static async Task ReadMatchersAsync(SchemaStepContext context, List<Employee> owners, string table, string ownerColumn, string orderColumn, Func<Employee, List<EmployeeCaptainPriority>> list, CancellationToken token)
        {
            Dictionary<string, Employee> byId = owners.ToDictionary(e => e.Id, StringComparer.Ordinal);
            await context.QueryAsync("SELECT " + ownerColumn + ", runtime, model, endpoint, minimum_tier, captain_id, login_id FROM " + table + " ORDER BY " + ownerColumn + ", " + orderColumn, reader =>
            {
                if (byId.TryGetValue(Text(reader, ownerColumn)!, out Employee? owner))
                {
                    list(owner).Add(new EmployeeCaptainPriority
                    {
                        Runtime = BlackBoxSqlDialect.ReadNullableEnum<AgentRuntimeEnum>(reader["runtime"]),
                        Model = Text(reader, "model"),
                        Endpoint = Text(reader, "endpoint"),
                        MinimumTier = BlackBoxSqlDialect.ReadNullableEnum<CaptainTierEnum>(reader["minimum_tier"]),
                        CaptainId = Text(reader, "captain_id"),
                        LoginId = Text(reader, "login_id")
                    });
                }

                return true;
            }, token).ConfigureAwait(false);
        }

        private static Employee FromReader(DbDataReader reader)
        {
            return new Employee
            {
                Id = Text(reader, "id")!,
                TenantId = Text(reader, "tenant_id"),
                UserId = Text(reader, "user_id"),
                Scope = BlackBoxSqlDialect.ReadEnum(reader["scope"], ScopeEnum.TenantWide),
                Name = Text(reader, "name")!,
                Description = Text(reader, "description"),
                PromptTemplateName = Text(reader, "prompt_template_name")!,
                IsBuiltIn = BlackBoxSqlDialect.ReadBool(reader["is_built_in"], false),
                DefaultCaptainId = Text(reader, "default_captain_id"),
                PriorityAvailability = BlackBoxSqlDialect.ReadEnum(reader["priority_availability"], EmployeePriorityAvailabilityEnum.FallThrough),
                PriorityExhaustion = BlackBoxSqlDialect.ReadEnum(reader["priority_exhaustion"], EmployeePriorityExhaustionEnum.Wait),
                SelectionStrategy = BlackBoxSqlDialect.ReadNullableEnum<CaptainSelectionStrategyEnum>(reader["selection_strategy"]),
                FirstResponseTimeoutMs = BlackBoxSqlDialect.ReadNullableInt(reader["first_response_timeout_ms"]),
                StageBudgetMinutes = BlackBoxSqlDialect.ReadNullableInt(reader["stage_budget_minutes"]),
                OverrunAction = ReadOverrunAction(reader)
            };
        }

        // Migration 165 gives this value its new name. The persona tables keep the old one until they are dropped.
        private static StageOverrunActionEnum? ReadOverrunAction(DbDataReader reader)
        {
            return Text(reader, "overrun_action") == "RerouteThenEscalate" ? StageOverrunActionEnum.RerouteThenTierUp : BlackBoxSqlDialect.ReadNullableEnum<StageOverrunActionEnum>(reader["overrun_action"]);
        }

        private static string? Text(DbDataReader reader, string column)
        {
            object value = reader[column];
            if (value == DBNull.Value) return null;
            string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            return text.Length == 0 ? null : text;
        }
    }
}
