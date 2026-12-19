namespace Armada.Helm.Rendering
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Spectre.Console;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// Writes a view of Insights as text: each value as the API worded it, and every table in blocks as wide as the terminal.
    /// </summary>
    public static class InsightsRendering
    {
        private const int _NameWidth = 30;
        // A column costs its text, a space on each side and a border.
        private const int _ColumnCost = 3;
        private static readonly Regex _Counts = new Regex(@"^(\S+ (?:of|for) \S+) \(([^,()]+)(?:,.*)?\)$", RegexOptions.CultureInvariant);
        private static readonly Regex _Measured = new Regex(@"^(.+) \(90th percentile .+\)$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Write a view.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <param name="definitions">Definitions, which name the columns.</param>
        /// <param name="headline">Also write the values of the whole range.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public static void Write(InsightsReport report, IReadOnlyList<InsightDefinition> definitions, bool headline)
        {
            ArgumentNullException.ThrowIfNull(report);
            ArgumentNullException.ThrowIfNull(definitions);
            Dictionary<string, string> names = definitions.ToDictionary(d => d.Id, d => d.Name, StringComparer.Ordinal);
            AnsiConsole.MarkupLine("[bold]" + (report.View == InsightViewEnum.A2a ? "A2A" : report.View.ToString()) + "[/] " + report.Period.From + " to " + report.Period.To + " [dim](" + Markup.Escape(report.TimeZone) + ")[/]");
            if (headline) Headline(report, names);
            Dictionary<string, string> rows = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (InsightRow row in report.Tables.SelectMany(t => t.Rows).Where(r => !String.IsNullOrEmpty(r.Name))) rows[row.Key] = row.Name!;
            // 168 hours of a week and every part of every day are pictures, not lists to read. --table prints one of them.
            List<string> left = new List<string>();
            foreach (InsightTable table in report.Tables)
            {
                if (headline && table.Rows.Count > 0 && (table.Id == "heatmap" || table.Rows.All(r => r.Group != null && r.Bucket == r.Key))) left.Add(table.Id);
                else Write(table, rows);
            }

            if (left.Count > 0) AnsiConsole.MarkupLine("\n[dim]Not shown, one row per day and part: " + Markup.Escape(String.Join(", ", left)) + ". Read one with --table.[/]");
            foreach (string note in report.Notes) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(InsightWords.Note(note)) + "[/]");
        }

        /// <summary>
        /// Write what a revision of an employee changed: each measure before and after, and what the comparison came to.
        /// </summary>
        /// <param name="effect">Effect.</param>
        /// <exception cref="ArgumentNullException">Thrown when the effect is null.</exception>
        public static void Write(RevisionEffect effect)
        {
            ArgumentNullException.ThrowIfNull(effect);
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(effect.EmployeeName) + "[/] revision " + effect.Number + (effect.PreviousNumber.HasValue ? " against revision " + effect.PreviousNumber : ", with no earlier revision to compare with"));
            foreach (InsightComparison measure in effect.Measures)
            {
                string verdict = Verdict(measure.Verdict);
                string name = InsightsService.Definitions().FirstOrDefault(d => d.Id == measure.DefinitionId)?.Name ?? measure.DefinitionId;
                AnsiConsole.MarkupLine("  " + Markup.Escape(name) + (verdict.Length == 0 ? "" : ": " + verdict));
                if (effect.PreviousNumber.HasValue) AnsiConsole.MarkupLine("    before  " + Cell(measure.Before));
                AnsiConsole.MarkupLine("    after   " + Cell(measure.After));
            }
        }

        /// <summary>
        /// A value as markup: the API's text, dimmed when it is unavailable or too small for a rate.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>Markup.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the value is null.</exception>
        public static string Cell(InsightValue value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return Cell(value, false);
        }

        private static string Cell(InsightValue value, bool brief)
        {
            string text = Markup.Escape(brief ? Brief(value) : Plain(value));
            return value.Unavailable || value.Withheld ? "[dim]" + text + "[/]" : text;
        }

        // The range before stands beside the value where the terminal has room, else below it.
        private static void Headline(InsightsReport report, Dictionary<string, string> names)
        {
            AnsiConsole.MarkupLine("[dim]Compared with " + report.Previous.From + " to " + report.Previous.To + "[/]");
            List<string> labels = report.Values.Keys.Select(k => names.GetValueOrDefault(k, k)).ToList();
            List<string> changes = report.Values.Keys.Select(k => Change(report.Comparisons.FirstOrDefault(c => c.DefinitionId == k))).ToList();
            int label = labels.Select(l => l.Length).DefaultIfEmpty(0).Max();
            int value = report.Values.Values.Select(v => Plain(v).Length).DefaultIfEmpty(0).Max();
            bool beside = label + value + changes.Select(c => Markup.Remove(c).Length).DefaultIfEmpty(0).Max() + 6 <= AnsiConsole.Profile.Width;
            int at = 0;
            foreach (InsightValue now in report.Values.Values)
            {
                string start = "  " + Markup.Escape(labels[at].PadRight(label)) + "  ";
                if (beside) AnsiConsole.MarkupLine((start + Cell(now) + (changes[at].Length == 0 ? "" : new string(' ', value - Plain(now).Length + 2) + changes[at])).TrimEnd());
                else
                {
                    AnsiConsole.MarkupLine(start + Cell(now, label + 4 + Plain(now).Length > AnsiConsole.Profile.Width));
                    if (changes[at].Length > 0) AnsiConsole.MarkupLine(new string(' ', label + 4) + changes[at]);
                }

                at++;
            }
        }

        private static void Write(InsightTable table, Dictionary<string, string> names)
        {
            AnsiConsole.MarkupLine("\n[bold]" + Markup.Escape(table.Title) + "[/] [dim]" + Markup.Escape(table.Id) + "[/]");
            if (table.Rows.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]" + Markup.Escape(table.Note == null ? "Nothing in this range." : InsightWords.Note(table.Note)) + "[/]");
                return;
            }

            bool heatmap = table.Id == "heatmap";
            List<string> keys = new List<string>();
            List<List<string>> fixedCells = new List<List<string>>();
            void Fixed(string title, Func<InsightRow, string> text)
            {
                List<string> cells = table.Rows.Select(text).ToList();
                if (cells.All(c => c.Length == 0)) return;
                keys.Add(title);
                fixedCells.Add(cells);
            }

            if (heatmap) Fixed("Day", r => r.Group ?? "");
            bool time = !heatmap && table.Rows.All(r => r.Bucket == r.Key);
            Fixed(heatmap ? "Hour" : time ? "Day" : "", r => heatmap ? r.Key + ":00" : time || table.Id == "by_lineage" ? r.Key : Shorten(r.Name ?? InsightWords.Part(table.Id, r.Key)));
            // A row without a bucket of its own is no day; a manager without a name in the report is left out, not shown as an id.
            if (!heatmap) Fixed(GroupTitle(table.Id, time), r => Shorten(GroupName(table.Id, r.Group, names)));
            if (table.Id == "by_lineage") Fixed("Employee", r => Shorten(r.Name ?? ""));
            if (!time && !heatmap) Fixed("When", r => r.Bucket ?? "");

            int room = AnsiConsole.Profile.Width - 1 - fixedCells.Select((cells, i) => Math.Max(keys[i].Length, cells.Max(c => c.Length)) + _ColumnCost).Sum();
            // Where not every column fits, a cell keeps its counts and its rate and leaves the interval out.
            int Width(string column, bool brief) => Math.Max(InsightWords.Short(column).Length, table.Rows.Max(r => r.Values.TryGetValue(column, out InsightValue? v) ? (brief ? Brief(v) : Plain(v)).Length : 0)) + _ColumnCost;
            bool narrow = table.Columns.Sum(c => Width(c, false)) > room;
            bool shortened = narrow && table.Rows.SelectMany(r => r.Values.Values).Any(v => !v.Withheld && Brief(v) != Plain(v));
            List<string> left = table.Columns.ToList();
            while (left.Count > 0)
            {
                List<string> block = new List<string>();
                int used = 0;
                foreach (string column in left)
                {
                    int width = Width(column, narrow);
                    if (block.Count > 0 && used + width > room) break;
                    block.Add(column);
                    used += width;
                }

                left.RemoveRange(0, block.Count);
                Draw(table, keys, fixedCells, block, narrow);
                // Only the first block says who the manager is.
                if (keys.Count > 1 && keys[1] == "Manager")
                {
                    room += Math.Max(keys[1].Length, fixedCells[1].Max(c => c.Length)) + _ColumnCost;
                    keys.RemoveAt(1);
                    fixedCells.RemoveAt(1);
                }
            }

            if (shortened) AnsiConsole.MarkupLine("[dim]A wider terminal, --csv and --json also have the intervals.[/]");
            if (table.Note != null) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(InsightWords.Note(table.Note)) + "[/]");
            if (table.Dropped > 0) AnsiConsole.MarkupLine("[dim]" + table.Dropped + " more rows. Use --limit or --csv.[/]");
        }

        private static void Draw(InsightTable table, List<string> keys, List<List<string>> fixedCells, List<string> columns, bool brief)
        {
            Table drawn = new Table().Border(TableBorder.Rounded).BorderColor(Color.DodgerBlue1);
            foreach (string key in keys) drawn.AddColumn(Markup.Escape(key));
            foreach (string column in columns) drawn.AddColumn(Markup.Escape(InsightWords.Short(column)));
            for (int i = 0; i < table.Rows.Count; i++)
            {
                InsightRow row = table.Rows[i];
                int at = i;
                drawn.AddRow(fixedCells.Select(c => Markup.Escape(c[at])).Concat(columns.Select(c => row.Values.TryGetValue(c, out InsightValue? value) ? Cell(value, brief) : "")).ToArray());
            }

            AnsiConsole.Write(drawn);
        }

        private static string GroupTitle(string table, bool time)
        {
            if (time) return "What";
            switch (table)
            {
                case "allowance": return "Window";
                case "allowance_share": return "Login";
                case "tier_regret": return "Tier";
                case "releases": return "Ended";
                case "by_lineage": return "Opened by";
                case "retunes": return "";
                default: return "Manager";
            }
        }

        private static string GroupName(string table, string? group, Dictionary<string, string> names)
        {
            if (String.IsNullOrEmpty(group) || table == "retunes") return "";
            if (names.TryGetValue(group, out string? name)) return name;
            return group.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal) ? "" : InsightWords.Part(table, group);
        }

        private static string Plain(InsightValue value)
        {
            return value.Unavailable ? "unavailable" : value.Text + (value.Estimated ? " (estimate)" : "");
        }

        private static string Brief(InsightValue value)
        {
            if (value.Unavailable) return "unavailable";
            Match counts = _Counts.Match(value.Text);
            if (counts.Success) return counts.Groups[1].Value + (value.Withheld ? "" : " (" + counts.Groups[2].Value + ")");
            Match measured = _Measured.Match(value.Text);
            return measured.Success ? measured.Groups[1].Value : Plain(value);
        }

        private static string Shorten(string text)
        {
            return text.Length <= _NameWidth ? text : text.Substring(0, _NameWidth - 3).TrimEnd() + "...";
        }

        private static string Verdict(InsightVerdictEnum verdict)
        {
            switch (verdict)
            {
                case InsightVerdictEnum.Better: return "[green]better[/]";
                case InsightVerdictEnum.Worse: return "[red]worse[/]";
                case InsightVerdictEnum.NoMeasurableChange: return "[dim]no measurable change yet[/]";
                case InsightVerdictEnum.NotEnoughData: return "[dim]too little to compare[/]";
                case InsightVerdictEnum.Unavailable: return "[dim]nothing to compare with[/]";
                default: return "";
            }
        }

        private static string Change(InsightComparison? change)
        {
            if (change == null || change.Verdict == InsightVerdictEnum.Unavailable) return "";
            switch (change.Verdict)
            {
                case InsightVerdictEnum.Better: return "[green]better than " + Markup.Escape(Brief(change.Before)) + "[/]";
                case InsightVerdictEnum.Worse: return "[red]worse than " + Markup.Escape(Brief(change.Before)) + "[/]";
                case InsightVerdictEnum.NoMeasurableChange: return "[dim]no measurable change yet[/]";
                case InsightVerdictEnum.NotEnoughData: return "[dim]too little to compare[/]";
                default: return "[dim]was " + Markup.Escape(Brief(change.Before)) + "[/]";
            }
        }
    }
}
