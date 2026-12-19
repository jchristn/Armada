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
    /// Take a secret grant back, with every grant passed down from it.
    /// </summary>
    [Description("Take a secret grant back")]
    public class SecretRevokeCommand : BaseCommand<SecretRevokeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretRevokeSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Revoke grant " + settings.Grant + "?",
                "Every grant passed down from it ends too. A run that has the value keeps it until it ends.")) return 1;

            await DeleteAsync("/api/v1/secret-grants/" + Uri.EscapeDataString(settings.Grant)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Revoked = settings.Grant });
            else AnsiConsole.MarkupLine("[green]Revoked[/] " + Markup.Escape(settings.Grant) + ". A run that has the value keeps it until it ends.");
            return 0;
        }
    }
}
