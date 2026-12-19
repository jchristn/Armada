namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Reads the database sources for paged queries and reports each one whose ORDER BY does not end with a unique column. Rows
    /// that tie have no fixed order between two queries, so without one a page can repeat a row and another can miss it.
    /// </summary>
    public static class PagedQueryOrderScanner
    {
        private const int _LinesBefore = 10;
        private const int _LinesAfter = 4;

        // A paging clause, or a call to a helper that adds one.
        private static readonly Regex _Paging = new Regex(@"\bOFFSET\b|\.Page\(|\bPageSql\(connection\)|BoundedPage\.ReadAsync\(|\bPageAsync\((?!<)|new KeysetPage\(", RegexOptions.Compiled);

        // The helpers themselves, which receive the order from their caller.
        private static readonly Regex _Declaration = new Regex(@"\bstatic\b|\bTask<EnumerationResult<\w+>> PageAsync<|^\s*(return|\?) "" (LIMIT|OFFSET)|""SELECT \* "" \+ fromWhere|selectSql \+ sql\.Page|return BlackBoxSqlPaging\.PageAsync\(_Sql, countSql|string last = |Tail = ", RegexOptions.Compiled);

        // Where the order ends: the paging clause, the helper call, or the end of the argument.
        private static readonly Regex _End = new Regex(@"LIMIT\b|OFFSET\b|\+\s*[\w.]*Page(Sql)?\(|;|"",\s*$|\w,\s*$", RegexOptions.Compiled | RegexOptions.Multiline);

        // A query that orders by the very text it groups by: each group is one row, so no two rows tie.
        private static readonly Regex _OrderedByGroup = new Regex(@"GROUP BY "" \+ (\w+) \+ "" ORDER BY "" \+ \1 \+ [\w.]*Page\(", RegexOptions.Compiled);

        private static readonly Regex _Order = new Regex(@"ORDER BY |""(?=[\w.]+ (?:"" \+ direction|ASC|DESC))", RegexOptions.Compiled);

        // An order built elsewhere; the builders are scanned on their own.
        private static readonly Regex _Delegated = new Regex(@"\b(OrderBy|OrderByClause|orderBy|orderClause|order)\b", RegexOptions.Compiled);

        // id, and the columns that are unique within what their query reads: a message's sequence in its thread, a revision of
        // one employee or mission, a budget's execution key, the mission of a wait, the user of one office's members, the entity of one person's snoozes of a kind, the employee or the task that is the primary key of its remote agent or A2A binding, the grouping key of a grouped query,
        // the release of a release run or workflow, a tool of one host, and the number of a change of one secret.
        private static readonly Regex _Unique = new Regex(@"\b(id|idOrder|sequence|revision|revision_number|execution_key|user_id|conversation_id|vessel_id|fingerprint|path_id|rule_id|entity_id|employee_id|task_id|directory|mission_id|release_id|tool|change_number)\b", RegexOptions.Compiled);

        /// <summary>
        /// Find the paged queries of one file whose order is not total.
        /// </summary>
        /// <param name="file">File label used in the result.</param>
        /// <param name="lines">Source lines.</param>
        /// <param name="found">Paged queries read, for a check that the scan sees them.</param>
        /// <returns>One line per offending query.</returns>
        public static List<string> Offenders(string file, string[] lines, out int found)
        {
            List<string> offenders = new List<string>();
            found = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.TrimStart().StartsWith("//", StringComparison.Ordinal) || !_Paging.IsMatch(line) || _Declaration.IsMatch(line)) continue;
                found++;
                if (line.Contains("new KeysetPage(", StringComparison.Ordinal) || _OrderedByGroup.IsMatch(line)) continue;
                string? order = OrderFor(lines, i);
                if (order == null || !EndsUnique(order)) offenders.Add(file + ":" + (i + 1) + " orders by " + (order ?? "nothing the scan can read"));
            }

            return offenders;
        }

        /// <summary>
        /// Find the ORDER BY texts of a file that builds orders for others and does not end one with a unique column.
        /// </summary>
        /// <param name="file">File label used in the result.</param>
        /// <param name="lines">Source lines.</param>
        /// <returns>One line per offending text.</returns>
        public static List<string> BuilderOffenders(string file, string[] lines)
        {
            return lines.Select((line, index) => new { line, index })
                .Where(item => item.line.Contains("\" ORDER BY ", StringComparison.Ordinal) && !item.line.TrimEnd().EndsWith("\" ORDER BY \";", StringComparison.Ordinal)
                    && !item.line.TrimEnd().EndsWith("(\" ORDER BY \");", StringComparison.Ordinal))
                .Where(item => !EndsUnique(item.line.Substring(item.line.LastIndexOf("ORDER BY ", StringComparison.Ordinal)).TrimEnd(';', ' ')))
                .Select(item => file + ":" + (item.index + 1) + " " + item.line.Trim())
                .ToList();
        }

        private static string? OrderFor(string[] lines, int index)
        {
            bool selectVariable = index + 1 < lines.Length && lines[index + 1].TrimStart().StartsWith("select,", StringComparison.Ordinal);
            for (int i = index; i >= Math.Max(0, index - _LinesBefore); i--)
            {
                // The statement before this one ends here, unless it built the text that this one passes on.
                if (i < index && !selectVariable && lines[i].TrimEnd().EndsWith(";", StringComparison.Ordinal)) break;
                string? order = Cut(String.Join("\n", lines.Skip(i).Take(index - i + 1)), lines[i]);
                if (order != null) return order;
            }

            for (int i = index + 1; i <= Math.Min(lines.Length - 1, index + _LinesAfter); i++)
            {
                string? order = Cut(lines[i], lines[i]);
                if (order != null) return order;
            }

            // The text a variable holds is checked where it is written, by BuilderOffenders.
            return _Delegated.IsMatch(String.Join("\n", lines.Skip(Math.Max(0, index - 3)).Take(4 + _LinesAfter))) ? "id (built by a helper)" : null;
        }

        private static string? Cut(string text, string firstLine)
        {
            Match last = _Order.Matches(firstLine).Cast<Match>().LastOrDefault(match => match.Value.StartsWith("ORDER", StringComparison.Ordinal))
                ?? _Order.Matches(firstLine).Cast<Match>().FirstOrDefault()!;
            if (last == null) return null;
            string order = text.Substring(text.IndexOf(firstLine, StringComparison.Ordinal) + last.Index + last.Length);
            Match end = _End.Match(order);
            return end.Success && end.Index > 0 ? order.Substring(0, end.Index + (end.Value.StartsWith("\"", StringComparison.Ordinal) ? 1 : 0)) : order;
        }

        private static bool EndsUnique(string order)
        {
            // A comma between the arguments of a function does not separate two sort columns.
            string columns = Regex.Replace(order, @"\([^()]*\)", match => match.Value.Replace(',', ' '));
            return _Unique.IsMatch(columns.Substring(columns.LastIndexOf(',') + 1));
        }
    }
}
