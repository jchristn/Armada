namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Show a lineage.
    /// </summary>
    [Description("Show a lineage with its work and the freeze that holds it")]
    public class LineageShowCommand : BaseCommand<LineageShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, LineageShowSettings settings, CancellationToken cancellationToken)
        {
            LineageDetail? detail = await GetAsync<LineageDetail>("/api/v1/lineages/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(detail);
                return 0;
            }

            if (detail == null) return 1;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(detail.Lineage.Id) + "[/] " + detail.Lineage.State + ", started by " + detail.Lineage.RootKind + " " + Markup.Escape(detail.Lineage.RootReference ?? ""));
            AnsiConsole.MarkupLine("  Root " + Markup.Escape(detail.Lineage.RootLineageId) + ": " + detail.RootTotals.Missions + " missions and " + detail.RootTotals.Turns + " turns in " + detail.RootTotals.Lineages + " lineages");
            if (detail.Hold != null) AnsiConsole.MarkupLine("  [red]Frozen[/] by " + Markup.Escape(detail.Hold.FreezeId) + ": " + Markup.Escape(detail.Hold.Reason ?? ""));
            foreach (LineageMission mission in detail.Missions)
                AnsiConsole.MarkupLine("  " + Markup.Escape(mission.Id) + " hop " + mission.Hop + " " + mission.Status + " [dim]" + Markup.Escape(mission.Title) + "[/]");
            foreach (Lineage caused in detail.Caused) AnsiConsole.MarkupLine("  opened " + Markup.Escape(caused.Id) + " " + caused.State);
            foreach (GuardEvent trip in detail.GuardEvents) AnsiConsole.MarkupLine("  guard " + trip.Guard + ": " + Markup.Escape(trip.Detail));
            return 0;
        }
    }
}
