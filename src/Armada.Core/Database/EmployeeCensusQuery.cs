namespace Armada.Core.Database
{
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Counts the employees of every tenant in three aggregate statements. Only groups leave the database, never a row per
    /// employee.
    /// </summary>
    internal static class EmployeeCensusQuery
    {
        private const string _Groups =
            "SELECT c.status, c.has_office, c.runtime_kind, c.has_reports, COUNT(*) AS employees FROM "
            + "(SELECT e.status, e.has_office, e.runtime_kind, CASE WHEN EXISTS (SELECT 1 FROM employees r WHERE r.tenant_id = e.tenant_id "
            + "AND r.parent_employee_id = e.id AND r.status <> 'Retired') THEN 1 ELSE 0 END AS has_reports FROM employees e) c "
            + "GROUP BY c.status, c.has_office, c.runtime_kind, c.has_reports;";

        private const string _Spans =
            "SELECT m.reports, COUNT(*) AS managers FROM (SELECT COUNT(*) AS reports FROM employees "
            + "WHERE parent_employee_id IS NOT NULL AND status <> 'Retired' GROUP BY tenant_id, parent_employee_id) m GROUP BY m.reports ORDER BY m.reports;";

        // Starts at the roots, so it reads each employee once and ends even when a cycle was written by hand.
        private const string _Depth =
            "WITH RECURSIVE levels (tenant_id, id, depth) AS ("
            + "SELECT tenant_id, id, 0 FROM employees WHERE parent_employee_id IS NULL AND status <> 'Retired' UNION ALL "
            + "SELECT e.tenant_id, e.id, l.depth + 1 FROM employees e INNER JOIN levels l ON e.tenant_id = l.tenant_id AND e.parent_employee_id = l.id "
            + "WHERE e.status <> 'Retired') SELECT COALESCE(MAX(depth), 0) FROM levels;";

        internal static async Task<EmployeeCensus> ReadAsync(BlackBoxSqlDialect sql, CancellationToken token)
        {
            EmployeeCensus census = new EmployeeCensus();
            using (DbConnection conn = sql.CreateConnection())
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                census.Groups = await sql.QueryAsync(conn, null, _Groups, null, reader => new EmployeeCensusGroup
                {
                    Status = BlackBoxSqlDialect.ReadEnum(reader["status"], EmployeeStatusEnum.Active),
                    HasOffice = BlackBoxSqlDialect.ReadBool(reader["has_office"], false),
                    RuntimeKind = BlackBoxSqlDialect.ReadEnum(reader["runtime_kind"], EmployeeRuntimeKindEnum.Local),
                    HasReports = BlackBoxSqlDialect.ReadBool(reader["has_reports"], false),
                    Employees = BlackBoxSqlDialect.ReadLong(reader["employees"], 0)
                }, token).ConfigureAwait(false);
                census.Spans = await sql.QueryAsync(conn, null, _Spans, null, reader => new ManagerSpan
                {
                    DirectReports = BlackBoxSqlDialect.ReadLong(reader["reports"], 0),
                    Managers = BlackBoxSqlDialect.ReadLong(reader["managers"], 0)
                }, token).ConfigureAwait(false);
                census.Depth = await sql.ScalarLongAsync(conn, null, _Depth, null, token).ConfigureAwait(false);
            }

            return census;
        }
    }
}
