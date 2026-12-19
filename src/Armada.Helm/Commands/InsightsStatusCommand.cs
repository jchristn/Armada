namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show how far the rollups behind Insights are behind.
    /// </summary>
    [Description("Show how fresh the numbers are, and their time zone")]
    public class InsightsStatusCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            InsightsRollupStatus? status = await GetAsync<InsightsRollupStatus>("/api/v1/insights/status").ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteJson(status);
            else if (status != null) Write(status);
            return 0;
        }

        internal static void Write(InsightsRollupStatus status)
        {
            AnsiConsole.MarkupLine("Days begin at midnight in [bold]" + Markup.Escape(status.TimeZone) + "[/].");
            Table table = TableRenderer.CreateTable("");
            table.AddColumn("Table").AddColumn("Last written (UTC)").AddColumn("Behind");
            foreach (InsightsRollupTable rolled in status.Tables)
                table.AddRow(Markup.Escape(rolled.Table), rolled.RolledUtc?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "never", rolled.LagSeconds.HasValue ? (rolled.LagSeconds.Value / 60).ToString("0", CultureInfo.InvariantCulture) + " min" : "unknown");
            AnsiConsole.Write(table);
            if (status.Problem != null) AnsiConsole.MarkupLine("[gold1]" + Markup.Escape(status.Problem) + "[/]");
        }
    }
}
