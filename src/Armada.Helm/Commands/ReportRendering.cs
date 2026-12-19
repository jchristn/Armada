namespace Armada.Helm.Commands
{
    using System;
    using Armada.Core.Models;
    using Spectre.Console;

    /// <summary>
    /// Writes one report to the console.
    /// </summary>
    public static class ReportRendering
    {
        /// <summary>
        /// Write a report: its heading, figures, issues, decisions and body.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <param name="server">Address of the Admiral, for links, or null to leave them out.</param>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public static void Write(Report report, string? server = null)
        {
            ArgumentNullException.ThrowIfNull(report);
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(report.Title) + "[/]");
            AnsiConsole.MarkupLine(Markup.Escape(report.Kind + ", " + report.Health + ", by " + (report.EmployeeName ?? report.EmployeeId) + ", " + report.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + " (" + report.Id + ")"));
            foreach (ReportMetric metric in report.Metrics)
            {
                string source = metric.Counted ? "counted by Armada" : "reported";
                AnsiConsole.MarkupLine("  " + Markup.Escape((metric.Label.Length > 0 ? metric.Label : metric.Name) + ": " + metric.Value + (metric.Unit == null ? "" : " " + metric.Unit) + " (" + source + ")"));
                if (server != null && metric.Source != null && metric.Source.StartsWith("/", StringComparison.Ordinal)) AnsiConsole.Profile.Out.Writer.WriteLine("    " + server.TrimEnd('/') + "/dashboard" + metric.Source);
            }

            foreach (string issue in report.Issues) AnsiConsole.MarkupLine("  Issue: " + Markup.Escape(issue));
            foreach (string decision in report.Decisions) AnsiConsole.MarkupLine("  Decision: " + Markup.Escape(decision));
            if (!String.IsNullOrWhiteSpace(report.Body))
            {
                AnsiConsole.WriteLine();
                AnsiConsole.WriteLine(report.Body);
            }
        }
    }
}
