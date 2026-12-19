namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Cancel a fleet action run.
    /// </summary>
    [Description("Cancel a fleet action run")]
    public class ActionCancelCommand : BaseCommand<ActionCancelSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ActionCancelSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Cancel run " + settings.RunId + "?",
                "Commands that run are killed, targets that wait are cancelled, and the voyages it started that have not landed are cancelled.")) return 1;

            FleetActionRun? run = await PostAsync<FleetActionRun>("/api/v1/fleet-action-runs/" + settings.RunId + "/cancel", new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(run);
                return 0;
            }

            AnsiConsole.MarkupLine($"[gold1]Run cancelled:[/] [bold]{Markup.Escape(settings.RunId)}[/]");
            return 0;
        }
    }
}
