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
    /// Delete a trigger and its signing secret; its fires stay.
    /// </summary>
    [Description("Delete a trigger")]
    public class TriggerRemoveCommand : BaseCommand<TriggerRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerRemoveSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Delete trigger " + settings.Name + "?",
                "Its signing secret goes with it, so its senders are refused. The record of its deliveries stays, and what it started goes on.")) return 1;

            await DeleteAsync("/api/v1/triggers/" + Uri.EscapeDataString(settings.Name)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Deleted = settings.Name });
            else AnsiConsole.MarkupLine("[green]Deleted[/] " + Markup.Escape(settings.Name));
            return 0;
        }
    }
}
