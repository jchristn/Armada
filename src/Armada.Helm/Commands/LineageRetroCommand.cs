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
    /// Show what a lineage took.
    /// </summary>
    [Description("Show what a lineage took, from start to close")]
    public class LineageRetroCommand : BaseCommand<LineageShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, LineageShowSettings settings, CancellationToken cancellationToken)
        {
            LineageRetrospective? retro = await GetAsync<LineageRetrospective>("/api/v1/lineages/" + Uri.EscapeDataString(settings.Id) + "/retrospective").ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(retro);
                return 0;
            }

            if (retro == null) return 1;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(retro.LineageId) + "[/] " + (retro.Final ? "closed " + retro.ClosedUtc.ToString("yyyy-MM-dd HH:mm") + " UTC after " : "still open, so far ") + Span(retro.ElapsedMs) + (retro.Final ? " [dim](" + Markup.Escape(retro.Id) + ")[/]" : ""));
            Grid grid = new Grid().AddColumn().AddColumn();
            grid.AddRow("Missions", retro.Missions + (retro.MissionsFailed > 0 ? ", " + retro.MissionsFailed + " failed" : "") + (retro.Lineages > 1 ? ", in " + retro.Lineages + " lineages" : ""));
            grid.AddRow("Turns", retro.Turns.ToString());
            grid.AddRow("Rework rounds", retro.ReworkRounds.ToString());
            grid.AddRow("Findings", !retro.Findings.Recorded ? "not recorded" : retro.Findings.Total == 0 ? "0"
                : retro.Findings.Total + " (" + retro.Findings.Upheld + " upheld, " + retro.Findings.Rejected + " rejected, " + retro.Findings.Deferred + " deferred, " + retro.Findings.Open + " open)");
            if (retro.Findings.Recorded) grid.AddRow("Disputes, escalations", retro.Disputes + ", " + retro.Escalations);
            grid.AddRow("Guard trips", retro.GuardTrips.ToString());
            grid.AddRow("Decisions by people", retro.AttentionActs + (retro.AttentionWaitedMs > 0 ? ", waited for " + Span(retro.AttentionWaitedMs) + " in all" : ""));
            grid.AddRow("Tokens", retro.Tokens.ToString("N0", System.Globalization.CultureInfo.InvariantCulture));
            AnsiConsole.Write(grid);
            return 0;
        }

        private static string Span(long milliseconds)
        {
            TimeSpan span = TimeSpan.FromMilliseconds(milliseconds);
            if (span.TotalDays >= 1) return (int)span.TotalDays + " d " + span.Hours + " h";
            if (span.TotalHours >= 1) return (int)span.TotalHours + " h " + span.Minutes + " min";
            return span.TotalMinutes >= 1 ? (int)span.TotalMinutes + " min" : (int)span.TotalSeconds + " s";
        }
    }
}
