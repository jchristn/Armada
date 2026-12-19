namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Remove a fleet.
    /// </summary>
    [Description("Remove a fleet")]
    public class FleetRemoveCommand : BaseCommand<FleetRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FleetRemoveSettings settings, CancellationToken cancellationToken)
        {
            string fleetId = settings.Id;
            if (!fleetId.StartsWith("flt_"))
            {
                EnumerationResult<Fleet>? fleetResult = await GetAllAsync<Fleet>("/api/v1/fleets").ConfigureAwait(false);
                List<Fleet>? fleets = fleetResult?.Objects;
                if (fleets != null)
                {
                    Fleet? match = EntityResolver.ResolveFleet(fleets, settings.Id);
                    if (match != null)
                    {
                        fleetId = match.Id;
                    }
                    else
                    {
                        HelmConsole.Error.MarkupLine($"[red]Fleet not found:[/] {Markup.Escape(settings.Id)}");
                        return 1;
                    }
                }
            }

            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Remove fleet " + settings.Id + "?",
                "Its vessels and their missions stay, and belong to no fleet.")) return 1;

            await DeleteAsync($"/api/v1/fleets/{fleetId}").ConfigureAwait(false);
            AnsiConsole.MarkupLine($"[gold1]Fleet removed:[/] [bold]{Markup.Escape(settings.Id)}[/]");
            return 0;
        }
    }
}
