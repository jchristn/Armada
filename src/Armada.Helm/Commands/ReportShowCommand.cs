namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Show one report or brief.
    /// </summary>
    [Description("Show a report")]
    public class ReportShowCommand : BaseCommand<ReportIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReportIdSettings settings, CancellationToken cancellationToken)
        {
            Report? report = await GetAsync<Report>("/api/v1/reports/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(report);
            else if (report != null) ReportRendering.Write(report, GetBaseUrl());
            return report == null ? 1 : 0;
        }
    }
}
