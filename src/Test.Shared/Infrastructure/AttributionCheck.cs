namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Postgresql;
    using Armada.Core.Database.Postgresql.Implementations;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Database.Sqlite.Implementations;

    /// <summary>
    /// Reads every table that has the attribution columns and finds the rows that lack one with no declared reason (AG-9.1).
    /// The end-to-end suites that write rows no other suite writes call it when their story is over.
    /// </summary>
    public static class AttributionCheck
    {
        // Rows that record what was said or asked, not a run. The login is on the turn or the stage that wrote them.
        private static readonly string[] _NoRun = new[] { "agent_messages", "agent_tasks", "consults", "disputes", "escalations", "findings", "plan_slices", "trigger_fires", "wakes" };

        // Tables with some of the columns that hold no row of work: what is counted from it, and records of their own kind.
        private static readonly string[] _NoWork = new[] { "employee_daily_rollups", "org_daily_rollups", "lineage_summaries" };

        /// <summary>
        /// Check every row of a database.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <returns>The tables that had rows.</returns>
        /// <exception cref="ArgumentNullException">Thrown when db is null.</exception>
        public static async Task<HashSet<string>> AssertAsync(DatabaseDriver db)
        {
            ArgumentNullException.ThrowIfNull(db);
            BlackBoxSqlDialect sql = db is PostgresqlDatabaseDriver postgresql ? new PostgresqlBlackBoxSqlDialect(postgresql) : new SqliteBlackBoxSqlDialect((SqliteDatabaseDriver)db);
            HashSet<string> columns = (await ColumnsAsync(db, sql).ConfigureAwait(false)).ToHashSet(StringComparer.Ordinal);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<string> wrong = new List<string>();
            foreach (string table in Tables(columns))
            {
                bool hasMission = columns.Contains(table + ".mission_id");
                string select = "SELECT " + (columns.Contains(table + ".id") ? "x.id" : "NULL") + " AS id" + String.Concat(AttributionColumns.All.Select(c => ", " + (Stored(table, c) is string stored && columns.Contains(table + "." + stored) ? "x." + stored : "'not kept'") + " AS " + c))
                    + ", l.root_kind AS root_kind, l.root_employee_id AS root_employee, " + (columns.Contains(table + ".captain_id") ? "(SELECT c.login_id FROM captains c WHERE c.id = x.captain_id)" : "NULL") + " AS captain_login, "
                    + "(SELECT CASE WHEN e.parent_employee_id IS NULL AND e.has_office = 0 THEN 'none' ELSE 'some' END FROM employees e WHERE e.id = x.employee_id) AS organization, "
                    + (hasMission ? "x.mission_id" : "NULL") + " AS mission, " + (table == "events" ? "x.event_type" : "NULL") + " AS label FROM " + table + " x LEFT JOIN lineages l ON l.id = " + (columns.Contains(table + ".lineage_id") ? "x.lineage_id" : "NULL") + " ORDER BY 1;";
                List<string> problems = (await sql.QueryAsync(select, null, reader =>
                {
                    Func<string, string?> read = name => BlackBoxSqlDialect.ReadString(reader[name]);
                    List<string> missing = AttributionColumns.All.Where(c => read(c) == null && !IsDeclared(table, c, read)).ToList();
                    return missing.Count == 0 ? "" : table + " " + read("id") + " " + read("label") + " (" + read("trigger_kind") + ", " + read("employee_id") + ") lacks " + String.Join(", ", missing);
                }, CancellationToken.None).ConfigureAwait(false));
                if (problems.Count > 0) seen.Add(table);
                wrong.AddRange(problems.Where(p => p.Length > 0));
            }

            Asserts.AssertEqual("", String.Join("\n", wrong.Take(40)), wrong.Count + " rows without their attribution");
            return seen;
        }

        /// <summary>
        /// The tables that hold rows of work.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <returns>Names.</returns>
        public static async Task<List<string>> TablesAsync(DatabaseDriver db)
        {
            ArgumentNullException.ThrowIfNull(db);
            BlackBoxSqlDialect sql = db is PostgresqlDatabaseDriver postgresql ? new PostgresqlBlackBoxSqlDialect(postgresql) : new SqliteBlackBoxSqlDialect((SqliteDatabaseDriver)db);
            return Tables((await ColumnsAsync(db, sql).ConfigureAwait(false)).ToHashSet(StringComparer.Ordinal));
        }

        // The declared reasons. Everything else is a row that some measure will miss.
        private static bool IsDeclared(string table, string column, Func<string, string?> read)
        {
            string? trigger = read("trigger_kind");
            bool nobody = read("employee_id") == null && (trigger == "Person" || trigger == "System");
            switch (column)
            {
                // A person's act on the organization, a mission with no employee, and what Armada records on its own.
                case "employee_id": return nobody;
                case "revision_id":
                case "duty": return nobody;
                // "Direct": a person's work with an employee that stands in no organization.
                case "executive_id": return read("root_employee") == null && (nobody || read("organization") != "some");
                case "objective_id": return read("root_kind") != "Objective";
                // A record about the organization or a conversation belongs to no piece of work, nor does a file a person adds.
                case "lineage_id": return read("mission") == null && (table == "events" || (table == "artifacts" && nobody));
                // The captain runs as the login of its host, or no captain ran.
                case "login_id": return _NoRun.Contains(table) || read("captain_login") == null;
                default: return false;
            }
        }

        private static List<string> Tables(HashSet<string> columns)
        {
            return columns.Select(c => c.Split('.')[0]).Distinct().Where(t => !_NoWork.Contains(t) && columns.Contains(t + ".employee_id") && columns.Contains(t + ".executive_id") && columns.Contains(t + "." + Stored(t, AttributionColumns.TriggerColumn))).OrderBy(t => t, StringComparer.Ordinal).ToList();
        }

        private static string Stored(string table, string column)
        {
            return column == AttributionColumns.TriggerColumn && table == "captain_selection_decisions" ? AttributionColumns.DecisionTriggerColumn : column;
        }

        private static Task<List<string>> ColumnsAsync(DatabaseDriver db, BlackBoxSqlDialect sql)
        {
            return sql.QueryAsync(db is PostgresqlDatabaseDriver ? "SELECT table_name || '.' || column_name FROM information_schema.columns WHERE table_schema = 'public';"
                : "SELECT m.name || '.' || c.name FROM sqlite_master m JOIN pragma_table_info(m.name) c WHERE m.type = 'table';", null, r => r.GetString(0), CancellationToken.None);
        }
    }
}
