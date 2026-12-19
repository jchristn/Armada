namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Delete a trigger and its signing secret; its fires stay.
    /// </summary>
    [Description("Delete a trigger")]
    public class TriggerRemoveCommand : BaseCommand<TriggerIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerIdSettings settings, CancellationToken cancellationToken)
        {
            await DeleteAsync("/api/v1/triggers/" + Uri.EscapeDataString(settings.Name)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Deleted = settings.Name });
            else AnsiConsole.MarkupLine("[green]Deleted[/] " + Markup.Escape(settings.Name));
            return 0;
        }
    }
}
