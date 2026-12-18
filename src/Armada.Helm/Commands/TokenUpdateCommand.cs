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
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Change what a token may do: the secrets a personal token may reveal.
    /// </summary>
    [Description("Change what a token may do")]
    public class TokenUpdateCommand : BaseCommand<TokenUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenUpdateSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Reveal == null)
            {
                HelmConsole.Error.MarkupLine("[red]Nothing to change.[/] Use --reveal <secrets>.");
                return 1;
            }

            RevealScope? scope = await PutAsync<RevealScope>("/api/v1/credentials/" + Uri.EscapeDataString(settings.Id) + "/reveal-scope", new RevealScopeRequest { Secrets = Split(settings.Reveal) }).ConfigureAwait(false);
            if (scope == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(scope);
            else ShowScope(scope);
            return 0;
        }

        internal static List<string> Split(string? names)
        {
            return (names ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        internal static void ShowScope(RevealScope scope)
        {
            AnsiConsole.MarkupLine(scope.Secrets.Count == 0
                ? "The token may reveal no secret."
                : "It may reveal " + Markup.Escape(String.Join(", ", scope.Secrets.Select(s => s.SecretId))) + ". Where captains run under the account this token is stored on, they can reveal with it too; see docs/VAULT.md.");
        }
    }
}
