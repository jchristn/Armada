namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Where one measure of the daily rollups comes from: a table, the column that places a row in a day, and the columns of
    /// the key. A column that a table lacks stays null, and then the measure cannot be filtered by it.
    /// </summary>
    internal sealed class RollupSource
    {
        internal string Measure { get; }

        internal string From { get; }

        internal string Time { get; }

        internal string Tenant { get; init; } = "x.tenant_id";

        internal string? Executive { get; init; } = "x.executive_id";

        internal string? Employee { get; init; } = "x.employee_id";

        internal string? Duty { get; init; } = null;

        internal string? Captain { get; init; } = null;

        internal string? Login { get; init; } = null;

        internal string? Vessel { get; init; } = null;

        internal string? Revision { get; init; } = null;

        internal string? Breakdown { get; init; } = null;

        internal string Amount { get; init; } = "COUNT(*)";

        internal string? Where { get; init; } = null;

        internal RollupSource(string measure, string from, string time)
        {
            Measure = measure;
            From = from;
            Time = time;
        }

        internal bool Supports(InsightDimensionEnum dimension)
        {
            return dimension == InsightDimensionEnum.Executive || ColumnOf(dimension) != null;
        }

        internal string? ColumnOf(InsightDimensionEnum dimension)
        {
            switch (dimension)
            {
                case InsightDimensionEnum.Executive: return Executive;
                case InsightDimensionEnum.Employee: return Employee;
                case InsightDimensionEnum.Duty: return Duty;
                case InsightDimensionEnum.Captain: return Captain;
                case InsightDimensionEnum.Login: return Login;
                case InsightDimensionEnum.Vessel: return Vessel;
                default: return Revision;
            }
        }

        // One row per key of one day of one tenant.
        internal string ToSql()
        {
            List<string> keys = new List<string>();
            List<string> columns = new List<string>();
            Add("executive_id", Executive, keys, columns);
            Add("employee_id", Employee, keys, columns);
            Add("duty", Duty, keys, columns);
            Add("captain_id", Captain, keys, columns);
            Add("login_id", Login, keys, columns);
            Add("vessel_id", Vessel, keys, columns);
            Add("revision_id", Revision, keys, columns);
            Add("breakdown", Breakdown, keys, columns);
            return "SELECT " + String.Join(", ", columns) + ", CAST(COALESCE(" + Amount + ", 0) AS BIGINT) AS amount FROM " + From + " WHERE " + Tenant + " = @tenant AND " + Time + " >= @from AND " + Time + " < @to"
                + (Where == null ? "" : " AND " + Where) + (keys.Count == 0 ? "" : " GROUP BY " + String.Join(", ", keys)) + " ORDER BY " + (keys.Count == 0 ? "1" : String.Join(", ", keys)) + ";";
        }

        private static bool IsLiteral(string expression)
        {
            return expression.StartsWith('\'') && expression.IndexOf('\'', 1) == expression.Length - 1;
        }

        private static void Add(string name, string? expression, List<string> keys, List<string> columns)
        {
            columns.Add((expression ?? "''") + " AS " + name);
            // PostgreSQL does not group by a constant.
            if (expression != null && !IsLiteral(expression)) keys.Add(expression);
        }
    }
}
