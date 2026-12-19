namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Delete a notification endpoint, its signing secret and its delivery log.
    /// </summary>
    [Description("Remove a notification endpoint")]
    public class NotifyRemoveCommand : BaseCommand<NotifyRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, NotifyRemoveSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Remove notification endpoint " + settings.Id + "?",
                "Its signing secret and its delivery log go with it.")) return 1;

            await DeleteAsync("/api/v1/notification-endpoints/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Deleted = settings.Id });
            else AnsiConsole.MarkupLine("[green]Removed[/] " + Markup.Escape(settings.Id));
            return 0;
        }
    }
}
