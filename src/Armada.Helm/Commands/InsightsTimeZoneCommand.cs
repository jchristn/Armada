namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Set the time zone in which the tenant counts its days.
    /// </summary>
    [Description("Set the time zone in which days are counted")]
    public class InsightsTimeZoneCommand : BaseCommand<InsightsTimeZoneSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InsightsTimeZoneSettings settings, CancellationToken cancellationToken)
        {
            InsightsRollupStatus? status = await PutAsync<InsightsRollupStatus>("/api/v1/insights/time-zone", new InsightsTimeZoneRequest { TimeZone = settings.TimeZone }).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteJson(status);
            else if (status != null) AnsiConsole.MarkupLine("[green]Days begin at midnight in " + Markup.Escape(status.TimeZone) + "[/]. The next pass counts the days whose rows are still there again.");
            return 0;
        }
    }
}
