namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Show a brief: one by id, or the newest one the caller may read.
    /// </summary>
    [Description("Show a brief")]
    public class BriefShowCommand : BaseCommand<BriefShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BriefShowSettings settings, CancellationToken cancellationToken)
        {
            Report? brief;
            if (!String.IsNullOrWhiteSpace(settings.Id))
            {
                brief = await GetAsync<Report>("/api/v1/reports/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            }
            else
            {
                EnumerationResult<Report>? page = await PostAsync<EnumerationResult<Report>>("/api/v1/reports/enumerate", new { MaxResults = 1, Kind = "Brief", EmployeeId = settings.Executive }).ConfigureAwait(false);
                brief = page?.Objects.FirstOrDefault();
            }

            if (IsJsonMode(settings))
            {
                WriteResponseJson(brief);
                return brief == null ? 1 : 0;
            }

            if (brief == null)
            {
                AnsiConsole.MarkupLine("[gold1]No brief yet.[/] A root executive files one on the schedule of its standing order.");
                return 1;
            }

            ReportRendering.Write(brief, GetBaseUrl());
            return 0;
        }
    }
}
