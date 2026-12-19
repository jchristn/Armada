namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the reports and briefs the caller may read, newest first.
    /// </summary>
    [Description("List reports and briefs")]
    public class ReportListCommand : BaseCommand<ReportListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReportListSettings settings, CancellationToken cancellationToken)
        {
            object body = new { MaxResults = Math.Clamp(settings.Max, 1, 1000), EmployeeId = settings.Employee, BelowEmployeeId = settings.Below, settings.Kind, settings.Health };
            EnumerationResult<Report>? page = await PostAsync<EnumerationResult<Report>>("/api/v1/reports/enumerate", body).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, "No reports.", "Employees file them with their work; a root executive files a brief.")) return 0;
            Table table = TableRenderer.CreateTable("Reports (" + (page?.TotalRecords ?? 0) + ")", null);
            foreach (string column in new[] { "Filed", "Kind", "Health", "By", "Title", "Id" }) table.AddColumn(column);
            foreach (Report report in page?.Objects ?? new List<Report>())
            {
                table.AddRow(report.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), report.Kind.ToString(), report.Health.ToString(),
                    Markup.Escape(report.EmployeeName ?? report.EmployeeId), Markup.Escape(report.Title), Markup.Escape(report.Id));
            }

            AnsiConsole.Write(table);
            ListNotes.WriteRest(page!, "--max");
            return 0;
        }
    }
}
