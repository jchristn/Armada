namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The employees of ten_system whose name the tenant default has already (part of <see cref="SystemTenantMoveStep"/>).
    /// A copy of a built-in employee that default has too is removed when nothing refers to it and nobody changed it;
    /// every other one keeps its rows and gets a free name with " (system)" added, and a built-in copy that keeps its rows
    /// is no longer built in, so that default has one of each. Not thread safe; it belongs to one run of the step.
    /// </summary>
    internal sealed class SystemTenantEmployees
    {
        #region Public-Members

        /// <summary>
        /// New names, by employee id.
        /// </summary>
        internal Dictionary<string, string> Renamed { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Rows removed, by table.
        /// </summary>
        internal Dictionary<string, long> Deleted { get; } = new Dictionary<string, long>(StringComparer.Ordinal);

        #endregion

        #region Private-Members

        private const string _Suffix = " (system)";

        // Rows that belong to an employee, which go with it. Every other column that names an employee is a reference.
        private static readonly string[] _OwnRows = new[] { "employee_duties", "employee_captain_priorities", "employee_ladder_rungs", "employee_outcome_stats", "employee_revisions" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Remove or rename every employee of ten_system whose name default has.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="layout">Tables and columns.</param>
        /// <param name="findings">Where each case is written.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task RunAsync(SchemaStepContext context, SystemTenantLayout layout, List<UpgradeFinding> findings, CancellationToken token)
        {
            if (!layout.Has("employees", "tenant_id")) return;
            string from = SystemTenantMoveStep.FromLiteral;
            string to = SystemTenantMoveStep.ToLiteral;
            List<string[]> clashes = await context.QueryAsync("SELECT s.id, s.name, s.is_built_in, s.change_number, (SELECT COUNT(*) FROM employee_revisions r WHERE r.employee_id = s.id), "
                + "(SELECT MAX(d.is_built_in) FROM employees d WHERE d.tenant_id = " + to + " AND d.name = s.name) "
                + "FROM employees s WHERE s.tenant_id = " + from + " AND EXISTS (SELECT 1 FROM employees d WHERE d.tenant_id = " + to + " AND d.name = s.name) ORDER BY s.name",
                reader => new[] { Text(reader[0]), Text(reader[1]), Text(reader[2]), Text(reader[3]), Text(reader[4]), Text(reader[5]) }, token).ConfigureAwait(false);
            if (clashes.Count == 0) return;

            // A copy that nobody changed and that the built-in employee of default can stand in for.
            HashSet<string> spare = new HashSet<string>(clashes.Where(c => c[2] == "1" && c[5] == "1" && c[3] == "0" && Number(c[4]) <= 1).Select(c => c[0]), StringComparer.Ordinal);
            await KeepReferencedAsync(context, layout, spare, token).ConfigureAwait(false);

            foreach (string[] clash in clashes)
            {
                string id = clash[0];
                string name = clash[1];
                if (spare.Contains(id))
                {
                    await DeleteAsync(context, layout, id, token).ConfigureAwait(false);
                    findings.Add(Removed(name));
                    continue;
                }

                string renamed = await FreeNameAsync(context, name, token).ConfigureAwait(false);
                await context.ExecuteAsync("UPDATE employees SET name = @name, is_built_in = 0 WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@name", renamed);
                    SchemaStepContext.Add(command, "@id", id);
                }, token).ConfigureAwait(false);
                foreach (KeyValuePair<string, HashSet<string>> table in layout.Columns.Where(t => t.Value.Contains("employee_id") && t.Value.Contains("employee_name")).OrderBy(t => t.Key, StringComparer.Ordinal))
                {
                    await context.ExecuteAsync("UPDATE " + table.Key + " SET employee_name = @name WHERE employee_id = @id", command =>
                    {
                        SchemaStepContext.Add(command, "@name", renamed);
                        SchemaStepContext.Add(command, "@id", id);
                    }, token).ConfigureAwait(false);
                }

                Renamed[id] = renamed;
                findings.Add(RenamedTo(name, renamed, clash[2] == "1"));
            }
        }

        /// <summary>
        /// Give every employee of ten_system whose handle default already has the first free handle from its name, so that it
        /// can move. Only a store that has handles (migration 218 and later) has anything to do.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="layout">Tables and columns.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task FreeHandlesAsync(SchemaStepContext context, SystemTenantLayout layout, CancellationToken token)
        {
            if (!layout.Has("employees", "handle")) return;
            string from = SystemTenantMoveStep.FromLiteral;
            string to = SystemTenantMoveStep.ToLiteral;
            List<string[]> taken = await context.QueryAsync("SELECT handle FROM employees WHERE handle IS NOT NULL AND tenant_id IN (" + from + ", " + to + ")",
                reader => new[] { Text(reader[0]) }, token).ConfigureAwait(false);
            HashSet<string> used = new HashSet<string>(taken.Select(row => row[0]), StringComparer.Ordinal);
            List<string[]> clashes = await context.QueryAsync("SELECT s.id, s.name FROM employees s WHERE s.tenant_id = " + from + " AND s.handle IS NOT NULL "
                + "AND EXISTS (SELECT 1 FROM employees d WHERE d.tenant_id = " + to + " AND d.handle = s.handle) ORDER BY s.id",
                reader => new[] { Text(reader[0]), Text(reader[1]) }, token).ConfigureAwait(false);
            foreach (string[] clash in clashes)
            {
                string handle = Armada.Core.Services.EmployeeHandles.FirstFree(Armada.Core.Services.EmployeeHandles.FromName(clash[1]), used);
                used.Add(handle);
                await context.ExecuteAsync("UPDATE employees SET handle = @handle WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@handle", handle);
                    SchemaStepContext.Add(command, "@id", clash[0]);
                }, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// The finding about a copy of a built-in employee that is removed.
        /// </summary>
        /// <param name="name">Employee name.</param>
        /// <returns>The finding.</returns>
        internal static UpgradeFinding Removed(string name)
        {
            return new UpgradeFinding(UpgradeFindingKindEnum.SystemTenantMoved, UpgradeFindingSeverityEnum.Info, "employee " + name,
                "The 1.x API key worked with a copy of the built-in employee " + name + ". Nothing uses it and the tenant default has its own " + name + ", so 2.0 does not keep the copy.");
        }

        /// <summary>
        /// The finding about an employee that gets another name.
        /// </summary>
        /// <param name="name">Name it had.</param>
        /// <param name="renamed">Name it has now.</param>
        /// <param name="builtIn">Whether it was a copy of a built-in employee.</param>
        /// <returns>The finding.</returns>
        internal static UpgradeFinding RenamedTo(string name, string renamed, bool builtIn)
        {
            string why = builtIn
                ? "It is a copy of a built-in employee that work of the 1.x API key used, so it keeps that work and is no longer built in."
                : "The tenant default has an employee of that name.";
            return new UpgradeFinding(UpgradeFindingKindEnum.SystemTenantMoved, UpgradeFindingSeverityEnum.Warning, "employee " + name,
                "The employee " + name + " of the 1.x API key is now " + renamed + " in the tenant default. " + why + " Rename or retire it if you do not need it.");
        }

        /// <summary>
        /// The name to try for an employee whose own is taken.
        /// </summary>
        /// <param name="name">Employee name.</param>
        /// <param name="i">Attempt, from 1.</param>
        /// <returns>The candidate.</returns>
        internal static string Candidate(string name, int i)
        {
            return name + (i == 1 ? _Suffix : " (system " + i.ToString(CultureInfo.InvariantCulture) + ")");
        }

        #endregion

        #region Private-Methods

        // Takes out of the spare set every employee that a row other than its own refers to. An employee that refers to a
        // spare one keeps it only while it stays itself, so this runs until nothing changes.
        private static async Task KeepReferencedAsync(SchemaStepContext context, SystemTenantLayout layout, HashSet<string> spare, CancellationToken token)
        {
            List<string> employeeColumns = layout.Columns["employees"].Where(IsReference).OrderBy(c => c, StringComparer.Ordinal).ToList();
            Dictionary<string, List<string>> referredBy = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string id in spare.ToList())
            {
                foreach (KeyValuePair<string, HashSet<string>> table in layout.Columns.Where(t => t.Key != "employees").OrderBy(t => t.Key, StringComparer.Ordinal))
                {
                    foreach (string column in table.Value.Where(IsReference).OrderBy(c => c, StringComparer.Ordinal))
                    {
                        if (column == "employee_id" && _OwnRows.Contains(table.Key)) continue;
                        if (await CountAsync(context, "SELECT COUNT(*) FROM " + table.Key + " WHERE " + column + " = @id", id, token).ConfigureAwait(false) == 0) continue;
                        spare.Remove(id);
                        break;
                    }

                    if (!spare.Contains(id)) break;
                }

                foreach (string column in employeeColumns)
                {
                    List<string> rows = await ReadAsync(context, "SELECT id FROM employees WHERE " + column + " = @id", id, token).ConfigureAwait(false);
                    if (!referredBy.TryGetValue(id, out List<string>? list)) referredBy[id] = list = new List<string>();
                    list.AddRange(rows.Where(r => r != id));
                }
            }

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (string id in spare.ToList())
                {
                    if (!referredBy.TryGetValue(id, out List<string>? by) || by.All(spare.Contains)) continue;
                    spare.Remove(id);
                    changed = true;
                }
            }
        }

        private static bool IsReference(string column)
        {
            return column.EndsWith("employee_id", StringComparison.Ordinal) || column.EndsWith("executive_id", StringComparison.Ordinal);
        }

        private async Task DeleteAsync(SchemaStepContext context, SystemTenantLayout layout, string id, CancellationToken token)
        {
            foreach (string table in _OwnRows.Where(t => layout.Has(t, "employee_id")))
                Count(table, await ExecuteAsync(context, "DELETE FROM " + table + " WHERE employee_id = @id", id, token).ConfigureAwait(false));
            Count("employees", await ExecuteAsync(context, "DELETE FROM employees WHERE id = @id", id, token).ConfigureAwait(false));
        }

        private void Count(string table, long rows)
        {
            Deleted[table] = (Deleted.TryGetValue(table, out long before) ? before : 0) + rows;
        }

        private static async Task<string> FreeNameAsync(SchemaStepContext context, string name, CancellationToken token)
        {
            for (int i = 1; ; i++)
            {
                string candidate = Candidate(name, i);
                long taken = await CountAsync(context, "SELECT COUNT(*) FROM employees WHERE name = @id AND tenant_id IN (" + SystemTenantMoveStep.FromLiteral + ", " + SystemTenantMoveStep.ToLiteral + ")", candidate, token).ConfigureAwait(false);
                if (taken == 0) return candidate;
            }
        }

        private static async Task<long> CountAsync(SchemaStepContext context, string sql, string id, CancellationToken token)
        {
            using (System.Data.Common.DbCommand command = context.CreateCommand(sql))
            {
                SchemaStepContext.Add(command, "@id", id);
                object? value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
                return value == null || value == DBNull.Value ? 0L : Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
        }

        private static async Task<List<string>> ReadAsync(SchemaStepContext context, string sql, string id, CancellationToken token)
        {
            List<string> values = new List<string>();
            using (System.Data.Common.DbCommand command = context.CreateCommand(sql))
            {
                SchemaStepContext.Add(command, "@id", id);
                using (System.Data.Common.DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(token).ConfigureAwait(false)) values.Add(Text(reader[0]));
                }
            }

            return values;
        }

        private static Task<int> ExecuteAsync(SchemaStepContext context, string sql, string id, CancellationToken token)
        {
            return context.ExecuteAsync(sql, command => SchemaStepContext.Add(command, "@id", id), token);
        }

        private static long Number(string value)
        {
            return Int64.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long number) ? number : 0;
        }

        private static string Text(object value)
        {
            return value == null || value == DBNull.Value ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        }

        #endregion
    }
}
