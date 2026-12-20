namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.Models;
    using Spectre.Console;

    /// <summary>
    /// The lines around a list: what to do when it is empty, and how to see the rest when it is longer than the page.
    /// </summary>
    internal static class ListNotes
    {
        // Returns true when the list is empty and that was said.
        internal static bool WroteEmpty(int count, string nothing, string next)
        {
            if (count > 0) return false;
            AnsiConsole.MarkupLine("[gold1]" + Markup.Escape(nothing) + "[/] " + Markup.Escape(next));
            return true;
        }

        // The first column of a list: what a person calls the row, with its ID whole on the line below. A column for the ID
        // alone would break it over lines at 80 columns, where it can no longer be copied.
        internal static TableColumn NamedColumn(string header, IEnumerable<string> ids)
        {
            return new TableColumn(header).NoWrap().Width(AnsiConsole.Profile.Width < 120 ? Math.Max(header.Length, ids.Select(i => i.Length).Append(28).Max()) : null);
        }

        internal static string Named(string? name, string id)
        {
            string title = Line(name, 90);
            if (title.Length == 0) return "[dim]" + Markup.Escape(id) + "[/]";
            return Markup.Escape(AnsiConsole.Profile.Width < 120 ? Fold(title, Math.Max(28, id.Length)) : title) + "\n[dim]" + Markup.Escape(id) + "[/]";
        }

        // The same, with a dim line between the name and the ID, such as the schedule of a standing order.
        internal static string Named(string? name, string? detail, string id)
        {
            string line = Line(detail, 90);
            if (line.Length == 0) return Named(name, id);
            int width = Math.Max(28, id.Length);
            string folded = AnsiConsole.Profile.Width < 120 ? Fold(line, width) : line;
            string named = Named(name, id);
            int cut = named.LastIndexOf("\n[dim]", StringComparison.Ordinal);
            string head = cut < 0 ? "" : named.Substring(0, cut) + "\n";
            return head + "[dim]" + Markup.Escape(folded) + "[/]\n[dim]" + Markup.Escape(id) + "[/]";
        }

        // Local time to the minute, as every list of the CLI shows it.
        internal static string When(DateTime? utc)
        {
            return utc.HasValue ? DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "";
        }

        // One line of text for a table cell.
        internal static string Line(string? text, int length = 80)
        {
            string line = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            return line.Length <= length ? line : line.Substring(0, length - 3) + "...";
        }

        // The column does not wrap, which keeps the ID whole; the name is broken here, between words.
        private static string Fold(string text, int width)
        {
            StringBuilder folded = new StringBuilder();
            int used = 0;
            // A name without spaces, such as that of a secret, is broken where the column ends.
            foreach (string word in text.Split(' ').SelectMany(w => w.Length <= width ? new[] { w } : w.Chunk(width).Select(c => new string(c))))
            {
                if (used > 0 && used + 1 + word.Length > width)
                {
                    folded.Append('\n');
                    used = 0;
                }
                else if (used > 0)
                {
                    folded.Append(' ');
                    used++;
                }

                folded.Append(word);
                used += word.Length;
            }

            return folded.ToString();
        }

        internal static void WriteRest<T>(EnumerationResult<T> page, string option) where T : class
        {
            ArgumentNullException.ThrowIfNull(page);
            if (page.TotalRecords > page.Objects.Count) AnsiConsole.MarkupLine("[dim]" + page.Objects.Count + " of " + page.TotalRecords + ". Use " + Markup.Escape(option) + " to see more.[/]");
        }
    }
}
