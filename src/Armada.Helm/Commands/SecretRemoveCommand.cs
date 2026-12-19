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
    /// Delete a secret and every reveal scope that names it.
    /// </summary>
    [Description("Delete a secret")]
    public class SecretRemoveCommand : BaseCommand<SecretRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretRemoveSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Delete secret " + settings.Name + "?",
                "Its value goes and cannot be brought back, and whatever uses it stops working. The record of its reveals stays.")) return 1;

            await DeleteAsync("/api/v1/secrets/" + Uri.EscapeDataString(settings.Name)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Deleted = settings.Name });
            else AnsiConsole.MarkupLine("[green]Deleted[/] " + Markup.Escape(settings.Name));
            return 0;
        }
    }
}
