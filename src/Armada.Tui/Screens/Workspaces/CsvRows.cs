namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Collections.Generic;
    using System.Text;

    /// <summary>
    /// Reads comma, semicolon or tab separated text into rows: quoted fields, doubled quotes and line breaks inside quotes.
    /// </summary>
    public static class CsvRows
    {
        /// <summary>
        /// Read rows.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="maxRows">Most rows to read.</param>
        /// <returns>Rows of fields. An empty line is left out.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is null.</exception>
        public static List<List<string>> Read(string text, int maxRows)
        {
            ArgumentNullException.ThrowIfNull(text);
            string source = text.TrimStart((char)0xFEFF);
            int lineEnd = source.IndexOfAny(new[] { (char)10, (char)13 });
            string first = lineEnd < 0 ? source : source.Substring(0, lineEnd);
            char separator = first.Contains(',') ? ',' : first.Contains('\t') ? '\t' : first.Contains(';') ? ';' : ',';
            List<List<string>> rows = new List<List<string>>();
            List<string> row = new List<string>();
            StringBuilder field = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < source.Length && rows.Count < maxRows; i++)
            {
                char c = source[i];
                if (quoted)
                {
                    if (c != '"') field.Append(c);
                    else if (i + 1 < source.Length && source[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else quoted = false;
                }
                else if (c == '"' && field.Length == 0) quoted = true;
                else if (c == separator)
                {
                    row.Add(field.ToString());
                    field.Clear();
                }
                else if (c == (char)10) EndRow(rows, ref row, field);
                else if (c != (char)13) field.Append(c);
            }

            if (rows.Count < maxRows && (field.Length > 0 || row.Count > 0)) EndRow(rows, ref row, field);
            return rows;
        }

        private static void EndRow(List<List<string>> rows, ref List<string> row, StringBuilder field)
        {
            row.Add(field.ToString());
            field.Clear();
            if (row.Count > 1 || row[0].Length > 0) rows.Add(row);
            row = new List<string>();
        }
    }
}
