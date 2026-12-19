namespace Armada.Helm.Commands
{
    using System.Linq;
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Activity;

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
            Lineage lineage = detail.Lineage;
            EntityNames names = await ReadNamesAsync(detail.Missions.Select(m => m.EmployeeId).Append(lineage.RootEmployeeId)).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(lineage.Id) + "[/] " + lineage.State + ". Started by: " + Markup.Escape(LineageText.Root(lineage.RootKind).ToLowerInvariant() + (lineage.RootEmployeeId == null ? "" : ", with " + names.Of(lineage.RootEmployeeId)))
                + (lineage.RootReference == null ? "" : " [dim]" + Markup.Escape(lineage.RootReference) + "[/]"));
            AnsiConsole.MarkupLine("  Everything from that start: " + detail.RootTotals.Missions + " missions, " + detail.RootTotals.Turns + " turns and " + detail.RootTotals.Lineages + (detail.RootTotals.Lineages == 1 ? " lineage" : " lineages"));
            if (detail.Hold != null) AnsiConsole.MarkupLine("  [gold1]Frozen[/]: " + Markup.Escape((detail.Hold.Reason ?? "no reason given").TrimEnd('.')) + ". " + MemberHints.Release(await ReadMemberAsync().ConfigureAwait(false), detail.Hold.FreezeId ?? "", FreezeScopeEnum.Lineage));
            if (detail.Missions.Count > 0) AnsiConsole.MarkupLine("[bold]Missions[/]");
            foreach (LineageMission mission in detail.Missions)
                AnsiConsole.MarkupLine("  " + OrganizationWords.Say(mission.Status) + ": " + Markup.Escape(mission.Title) + (mission.EmployeeId == null ? "" : ", " + Markup.Escape(names.Of(mission.EmployeeId)!))
                    + " [dim]step " + mission.Hop + ", " + Markup.Escape(mission.Id) + "[/]");
            if (detail.Caused.Count > 0) AnsiConsole.MarkupLine("[bold]Lineages it started[/]");
            foreach (Lineage caused in detail.Caused) AnsiConsole.MarkupLine("  " + Markup.Escape(caused.Id) + " " + caused.State);
            if (detail.GuardEvents.Count > 0) AnsiConsole.MarkupLine("[bold]Limits reached[/]");
            foreach (GuardEvent trip in detail.GuardEvents) AnsiConsole.MarkupLine("  " + OrganizationWords.Time(trip.CreatedUtc) + " " + Markup.Escape(trip.Detail));
            return 0;
        }
    }
}
