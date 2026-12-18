namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Delete a secret and every reveal scope that names it.
    /// </summary>
    [Description("Delete a secret")]
    public class SecretRemoveCommand : BaseCommand<SecretIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretIdSettings settings, CancellationToken cancellationToken)
        {
            await DeleteAsync("/api/v1/secrets/" + Uri.EscapeDataString(settings.Name)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Deleted = settings.Name });
            else AnsiConsole.MarkupLine("[green]Deleted[/] " + Markup.Escape(settings.Name));
            return 0;
        }
    }
}
