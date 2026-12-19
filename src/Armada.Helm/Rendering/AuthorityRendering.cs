namespace Armada.Helm.Rendering
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Spectre.Console;
    using Armada.Core.Models;

    /// <summary>
    /// Prints what an employee may do without asking, what it asks for, and what authority does not reach.
    /// </summary>
    public static class AuthorityRendering
    {
        /// <summary>
        /// Print a preview.
        /// </summary>
        /// <param name="preview">Preview.</param>
        /// <exception cref="ArgumentNullException">Thrown when the preview is null.</exception>
        public static void Write(AuthorityPreview preview)
        {
            ArgumentNullException.ThrowIfNull(preview);
            Write(preview.Lines, preview.NotCovered, preview.Containment);
        }

        /// <summary>
        /// Print the parts of a preview.
        /// </summary>
        /// <param name="lines">One line for each kind of authority.</param>
        /// <param name="notCovered">What authority does not reach.</param>
        /// <param name="containment">What separates captains from the Admiral, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when a list is null.</exception>
        public static void Write(List<AuthorityPreviewLine> lines, List<string> notCovered, ContainmentStatement? containment)
        {
            ArgumentNullException.ThrowIfNull(lines);
            ArgumentNullException.ThrowIfNull(notCovered);
            List<AuthorityPreviewLine> allowed = lines.Where(l => l.WithoutAsking).ToList();
            if (allowed.Count == 0) AnsiConsole.MarkupLine("[bold]It may do nothing without asking.[/] It reads, and asks a person before everything else.");
            else
            {
                AnsiConsole.MarkupLine("[bold]Without asking[/]");
                foreach (AuthorityPreviewLine line in allowed) AnsiConsole.MarkupLine("  " + Markup.Escape(line.Text));
            }

            List<AuthorityPreviewLine> asks = lines.Where(l => !l.WithoutAsking && l.CanBeGranted).ToList();
            if (asks.Count > 0) AnsiConsole.MarkupLine("[bold]Asks you first[/]");
            foreach (AuthorityPreviewLine line in asks) AnsiConsole.MarkupLine("  " + Markup.Escape(line.Text));
            if (notCovered.Count > 0) AnsiConsole.MarkupLine("[bold]What these permissions do not limit[/]");
            foreach (string text in notCovered) AnsiConsole.MarkupLine("  " + Markup.Escape(text));
            if (containment == null) return;
            AnsiConsole.MarkupLine("[bold]Containment[/]");
            foreach (string? text in new[] { containment.Reason, containment.Protects, containment.Recommendation })
                if (!String.IsNullOrEmpty(text)) AnsiConsole.MarkupLine("  " + Markup.Escape(text));
        }
    }
}
