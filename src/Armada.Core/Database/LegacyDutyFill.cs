namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Fills the duty of the rows of one table that name an employee and have no duty yet, in the upgrade to 2.0 (AG-1.5,
    /// AG-1.9). A row whose employee id points at an employee with exactly one duty takes that duty, so a custom persona
    /// built on a built-in template keeps the duty its employee got; any other row takes the duty its name implies.
    /// Stateless and thread safe. A second run changes nothing.
    /// </summary>
    internal static class LegacyDutyFill
    {
        /// <summary>
        /// Fill the duties of a table.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="table">Table with a duty column.</param>
        /// <param name="nameColumn">Column with the employee or persona name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of rows filled.</returns>
        internal static async Task<long> FillAsync(SchemaStepContext context, string table, string nameColumn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            bool hasId = await context.ColumnExistsAsync(table, "employee_id", token).ConfigureAwait(false);
            Dictionary<string, DutyEnum> single = hasId ? await SingleDutiesAsync(context, token).ConfigureAwait(false) : new Dictionary<string, DutyEnum>(StringComparer.Ordinal);
            string idColumn = hasId ? "employee_id" : "NULL";
            List<KeyValuePair<string?, string>> rows = await context.QueryAsync("SELECT DISTINCT " + idColumn + ", " + nameColumn + " FROM " + table + " WHERE duty IS NULL AND " + nameColumn + " IS NOT NULL", reader =>
                new KeyValuePair<string?, string>(reader.IsDBNull(0) ? null : reader.GetString(0), reader.GetString(1)), token).ConfigureAwait(false);
            long filled = 0;
            foreach (KeyValuePair<string?, string> row in rows.Where(r => !String.IsNullOrWhiteSpace(r.Value)))
            {
                DutyEnum duty = row.Key != null && single.TryGetValue(row.Key, out DutyEnum own) ? own : LegacyPersonaDuties.DutyFor(row.Value);
                string byId = !hasId ? "" : row.Key == null ? " AND employee_id IS NULL" : " AND employee_id = @employee_id";
                filled += await context.ExecuteAsync("UPDATE " + table + " SET duty = @duty WHERE duty IS NULL AND " + nameColumn + " = @name" + byId, (DbCommand command) =>
                {
                    SchemaStepContext.Add(command, "@duty", duty.ToString());
                    SchemaStepContext.Add(command, "@name", row.Value);
                    if (hasId && row.Key != null) SchemaStepContext.Add(command, "@employee_id", row.Key);
                }, token).ConfigureAwait(false);
            }

            return filled;
        }

        private static async Task<Dictionary<string, DutyEnum>> SingleDutiesAsync(SchemaStepContext context, CancellationToken token)
        {
            Dictionary<string, DutyEnum> single = new Dictionary<string, DutyEnum>(StringComparer.Ordinal);
            if (!await context.TableExistsAsync(EmployeesSchema.DutiesTable, token).ConfigureAwait(false)) return single;
            List<KeyValuePair<string, string>> duties = await context.QueryAsync("SELECT employee_id, duty FROM " + EmployeesSchema.DutiesTable, reader =>
                new KeyValuePair<string, string>(reader.GetString(0), reader.GetString(1)), token).ConfigureAwait(false);
            foreach (IGrouping<string, KeyValuePair<string, string>> employee in duties.GroupBy(d => d.Key, StringComparer.Ordinal))
            {
                List<string> names = employee.Select(d => d.Value).Distinct(StringComparer.Ordinal).ToList();
                if (names.Count == 1 && Enum.TryParse(names[0], out DutyEnum duty)) single[employee.Key] = duty;
            }

            return single;
        }
    }
}
