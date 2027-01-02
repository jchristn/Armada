namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Retry a failed mission: the Admiral restarts it as it was defined, with its employee, duty, captain and place in its voyage.
    /// </summary>
    [Description("Retry a failed mission (starts it again as it was defined)")]
    public class MissionRetryCommand : BaseCommand<MissionRetrySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, MissionRetrySettings settings, CancellationToken cancellationToken)
        {
            // Resolve mission
            Mission? mission = null;
            if (settings.Id.StartsWith("msn_"))
            {
                mission = await GetAsync<Mission>($"/api/v1/missions/{settings.Id}").ConfigureAwait(false);
            }

            if (mission == null)
            {
                EnumerationResult<Mission>? allResult = await GetAllAsync<Mission>("/api/v1/missions").ConfigureAwait(false);
                List<Mission>? all = allResult?.Objects;
                if (all != null)
                    mission = EntityResolver.ResolveMission(all, settings.Id);
            }

            if (mission == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Mission not found:[/] {Markup.Escape(settings.Id)}");
                return 1;
            }

            if (mission.Status != MissionStatusEnum.Failed && mission.Status != MissionStatusEnum.Cancelled)
            {
                AnsiConsole.MarkupLine($"[gold1]Mission is {StatusWords.Name(mission.Status.ToString())}, not Failed or Cancelled.[/] Only failed/cancelled missions can be retried.");
                return 1;
            }

            // A copy would lose what defines the work: employee, duty, mode, captain, dependencies and review.
            Mission? restarted = await PostAsync<Mission>($"/api/v1/missions/{Uri.EscapeDataString(mission.Id)}/restart", new { }).ConfigureAwait(false);
            if (restarted == null)
            {
                HelmConsole.Error.MarkupLine("[red]The Admiral did not answer with the restarted mission.[/] Check it with [green]armada mission show " + Markup.Escape(mission.Id) + "[/].");
                return 1;
            }

            AnsiConsole.MarkupLine($"[green]Mission restarted![/] {Markup.Escape(restarted.Title)} [dim]({Markup.Escape(restarted.Id)})[/] Status: [bold]{StatusWords.Name(restarted.Status.ToString())}[/]");
            AnsiConsole.MarkupLine($"  Run [green]armada watch[/] to monitor progress.");
            return 0;
        }
    }
}
