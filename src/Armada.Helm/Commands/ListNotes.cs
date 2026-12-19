namespace Armada.Helm.Commands
{
    using System;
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

        internal static void WriteRest<T>(EnumerationResult<T> page, string option) where T : class
        {
            ArgumentNullException.ThrowIfNull(page);
            if (page.TotalRecords > page.Objects.Count) AnsiConsole.MarkupLine("[dim]" + page.Objects.Count + " of " + page.TotalRecords + ". Use " + Markup.Escape(option) + " to see more.[/]");
        }
    }
}
