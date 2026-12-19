namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Client;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List the reports and briefs the caller may read, newest first.
    /// </summary>
    [Description("List reports and briefs")]
    public class ReportListCommand : BaseCommand<ReportListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReportListSettings settings, CancellationToken cancellationToken)
        {
            object body = new { EmployeeId = settings.Employee, BelowEmployeeId = settings.Below, settings.Kind, settings.Health };
            EnumerationResult<Report>? page = await PostAsync<EnumerationResult<Report>>("/api/v1/reports/enumerate" + PagingArguments.Querystring(settings.ApplyPaging(new PagedQuery(), 25)), body).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            bool filtered = settings.Employee != null || settings.Below != null || settings.Kind != null || settings.Health != null;
            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, filtered ? "No report matches." : "No reports.", filtered ? "Leave out the filters to see all." : "Employees file them with their work; a root executive files a brief.")) return 0;
            Table table = TableRenderer.CreateTable("Reports (" + (page?.TotalRecords ?? 0) + ")", null);
            table.AddColumn(ListNotes.NamedColumn("Report", page!.Objects.Select(r => r.Id)));
            foreach (string column in new[] { "Kind", "Health", "By", "Filed" }) table.AddColumn(column);
            foreach (Report report in page.Objects)
            {
                table.AddRow(ListNotes.Named(report.Title, report.Id), report.Kind.ToString(), report.Health.ToString(),
                    Markup.Escape(report.EmployeeName ?? report.EmployeeId), ListNotes.When(report.CreatedUtc));
            }

            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }
    }
}
