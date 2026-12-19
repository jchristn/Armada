namespace Armada.Helm.Rendering
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Writes a view of Insights to the terminal. A value prints as its text, so a withheld or an unavailable one never reads
    /// as zero.
    /// </summary>
    public static class InsightsRendering
    {
        /// <summary>
        /// Write a view.
        /// </summary>
        /// <param name="report">View.</param>
        /// <param name="definitions">Definitions, for the names of the columns.</param>
        /// <param name="headline">Whether to write the headline values above the tables.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Write(InsightsReport report, IReadOnlyList<InsightDefinition> definitions, bool headline)
        {
            ArgumentNullException.ThrowIfNull(report);
            ArgumentNullException.ThrowIfNull(definitions);
            Dictionary<string, string> names = definitions.ToDictionary(d => d.Id, d => d.Name, StringComparer.Ordinal);
            AnsiConsole.MarkupLine("[bold]" + report.View + "[/] " + report.Period.From + " to " + report.Period.To + " [dim](" + Markup.Escape(report.TimeZone) + ", against " + report.Previous.From + " to " + report.Previous.To + ")[/]");
            if (headline)
            {
                Grid grid = new Grid().AddColumn().AddColumn().AddColumn();
                foreach (KeyValuePair<string, InsightValue> value in report.Values)
                {
                    InsightComparison? change = report.Comparisons.FirstOrDefault(c => c.DefinitionId == value.Key);
                    grid.AddRow(Markup.Escape(names.GetValueOrDefault(value.Key, value.Key)), Cell(value.Value), Change(change));
                }

                AnsiConsole.Write(grid);
            }

            foreach (InsightTable table in report.Tables) Write(table, names);
            foreach (string note in report.Notes) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(note) + "[/]");
        }

        private static void Write(InsightTable table, Dictionary<string, string> names)
        {
            AnsiConsole.MarkupLine("\n[bold]" + Markup.Escape(table.Title) + "[/] [dim]" + Markup.Escape(table.Id) + "[/]");
            if (table.Rows.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]" + Markup.Escape(table.Note ?? "Nothing in this range.") + "[/]");
                return;
            }

            bool bucket = table.Rows.Any(r => r.Bucket != null && r.Bucket != r.Key);
            bool group = table.Rows.Any(r => !String.IsNullOrEmpty(r.Group));
            Table drawn = TableRenderer.CreateTable("");
            if (bucket) drawn.AddColumn("Day");
            if (group) drawn.AddColumn("Group");
            drawn.AddColumn("");
            foreach (string column in table.Columns) drawn.AddColumn(Markup.Escape(names.GetValueOrDefault(column, column)));
            foreach (InsightRow row in table.Rows)
            {
                List<string> cells = new List<string>();
                if (bucket) cells.Add(Markup.Escape(row.Bucket ?? ""));
                if (group) cells.Add(Markup.Escape(row.Group ?? ""));
                cells.Add(Markup.Escape(row.Name ?? row.Key));
                cells.AddRange(table.Columns.Select(c => row.Values.TryGetValue(c, out InsightValue? value) ? Cell(value) : ""));
                drawn.AddRow(cells.ToArray());
            }

            AnsiConsole.Write(drawn);
            if (table.Note != null) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(table.Note) + "[/]");
            if (table.Dropped > 0) AnsiConsole.MarkupLine("[dim]" + table.Dropped + " more rows. Use --limit or --csv.[/]");
        }

        /// <summary>
        /// A value as markup.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>Markup.</returns>
        /// <exception cref="ArgumentNullException">Thrown when value is null.</exception>
        public static string Cell(InsightValue value)
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value.Unavailable) return "[dim]unavailable[/]";
            return (value.Withheld ? "[dim]" : "") + Markup.Escape(value.Text + (value.Estimated ? " (estimate)" : "")) + (value.Withheld ? "[/]" : "");
        }

        private static string Change(InsightComparison? change)
        {
            if (change == null || change.Verdict == InsightVerdictEnum.Unavailable) return "";
            switch (change.Verdict)
            {
                case InsightVerdictEnum.Better: return "[green]better than " + Markup.Escape(change.Before.Text) + "[/]";
                case InsightVerdictEnum.Worse: return "[red]worse than " + Markup.Escape(change.Before.Text) + "[/]";
                case InsightVerdictEnum.NoMeasurableChange: return "[dim]no measurable change[/]";
                case InsightVerdictEnum.NotEnoughData: return "[dim]not enough data to compare[/]";
                default: return "[dim]was " + Markup.Escape(change.Before.Text) + "[/]";
            }
        }
    }
}
