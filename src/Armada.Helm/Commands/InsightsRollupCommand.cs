namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Count a range of days again.
    /// </summary>
    [Description("Count a range of days again")]
    public class InsightsRollupCommand : BaseCommand<InsightsRollupSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InsightsRollupSettings settings, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(settings.From))
            {
                HelmConsole.Error.MarkupLine("[red]--from is required: the first day, as yyyy-MM-dd.[/]");
                return 1;
            }

            InsightsRollupResult? result = await PostAsync<InsightsRollupResult>("/api/v1/insights/rollup", new InsightsRollupRequest { From = settings.From, To = settings.To ?? settings.From }).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteJson(result);
            else if (result != null) AnsiConsole.MarkupLine("[green]Counted " + result.Days + (result.Days == 1 ? " day" : " days") + " again[/], " + Markup.Escape(result.From + " to " + result.To + " in " + result.TimeZone) + ".");
            return 0;
        }
    }
}
