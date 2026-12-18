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
    /// Print the value of a stored token.
    /// </summary>
    [Description("Print the value of a stored token")]
    public class TokenRevealCommand : BaseCommand<TokenRevealSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenRevealSettings settings, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(settings.Reason))
            {
                HelmConsole.Error.MarkupLine("[red]--reason <text> is required.[/] It is recorded, and the owner of the token sees it.");
                return 1;
            }

            RevealedCredential? revealed = await PostAsync<RevealedCredential>("/api/v1/credentials/" + Uri.EscapeDataString(settings.Id) + "/reveal", new RevealRequest { Reason = settings.Reason }).ConfigureAwait(false);
            if (revealed == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(revealed);
            else Console.Out.WriteLine(revealed.BearerToken);
            return 0;
        }
    }
}
