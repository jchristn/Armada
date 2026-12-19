namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Revoke a token.
    /// </summary>
    [Description("Revoke a token")]
    public class TokenRevokeCommand : BaseCommand<TokenRevokeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenRevokeSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, settings.Json, "Revoke token " + settings.Id + "?",
                "Every program that uses it is refused at once. It cannot be brought back.")) return 1;

            await DeleteAsync("/api/v1/credentials/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (settings.Json) WriteResponseJson(new { settings.Id, Revoked = true });
            else AnsiConsole.MarkupLine("[green]Revoked[/] " + Markup.Escape(settings.Id));
            return 0;
        }
    }
}
