namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text;
    using Armada.Core.Models;

    /// <summary>
    /// Writes an Insights view as CSV: one line per row and column of its tables, so that every line carries its interval, its
    /// flags and its reason.
    /// </summary>
    public static class InsightsCsv
    {
        private static readonly string[] _Header = new[]
        {
            "View", "Table", "Period", "Group", "Key", "Name", "Measure", "Value", "Numerator", "Denominator", "Lower95", "Upper95", "Percentile90", "Unit", "Withheld", "Estimated", "Unavailable", "Reason", "From", "To", "TimeZone"
        };

        /// <summary>
        /// Write a report.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <returns>CSV with a header row. The headline values are the table "values".</returns>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public static string Write(InsightsReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            StringBuilder csv = new StringBuilder();
            Row(csv, _Header);
            foreach (KeyValuePair<string, InsightValue> value in report.Values) Write(csv, report, "values", new InsightRow(), value.Key, value.Value);
            foreach (InsightTable table in report.Tables)
            {
                foreach (InsightRow row in table.Rows)
                {
                    foreach (string column in table.Columns)
                    {
                        if (row.Values.TryGetValue(column, out InsightValue? value)) Write(csv, report, table.Id, row, column, value);
                    }
                }
            }

            return csv.ToString();
        }

        private static void Write(StringBuilder csv, InsightsReport report, string table, InsightRow row, string column, InsightValue value)
        {
            Row(csv, new[]
            {
                report.View.ToString(), table, row.Bucket, row.Group, row.Key, row.Name, column, Number(value.Value), value.Numerator?.ToString(CultureInfo.InvariantCulture), value.Denominator?.ToString(CultureInfo.InvariantCulture),
                Number(value.Lower), Number(value.Upper), Number(value.P90), value.Unit.ToString(), Flag(value.Withheld), Flag(value.Estimated), Flag(value.Unavailable), value.UnavailableReason, report.Period.From, report.Period.To, report.TimeZone
            });
        }

        private static string? Number(double? value)
        {
            return value?.ToString("0.######", CultureInfo.InvariantCulture);
        }

        private static string Flag(bool value)
        {
            return value ? "true" : "false";
        }

        private static void Row(StringBuilder csv, IReadOnlyList<string?> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (i > 0) csv.Append(',');
                string value = values[i] ?? String.Empty;
                // A name may come from anyone. A spreadsheet runs a cell that starts with one of these characters.
                if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value;
                if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0) value = "\"" + value.Replace("\"", "\"\"") + "\"";
                csv.Append(value);
            }

            csv.Append("\r\n");
        }
    }
}
