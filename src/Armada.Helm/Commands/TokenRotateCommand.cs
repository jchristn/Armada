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
    /// Replace the value of a token.
    /// </summary>
    [Description("Replace the value of a token")]
    public class TokenRotateCommand : BaseCommand<TokenRotateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenRotateSettings settings, CancellationToken cancellationToken)
        {
            if (settings.IssuedBeforeUpgrade == !String.IsNullOrWhiteSpace(settings.Id))
            {
                HelmConsole.Error.MarkupLine("[red]Give a credential id, or --issued-before-upgrade.[/]");
                return 1;
            }

            if (!HelmConfirmation.Ask(settings.Yes, settings.Json, settings.IssuedBeforeUpgrade ? "Replace every token that a 1.x release issued?" : "Replace the value of token " + settings.Id + "?",
                "The old value stops working at once, and every program that uses it needs the new one.")) return 1;

            if (!settings.IssuedBeforeUpgrade)
            {
                Credential? replaced = await PostAsync<Credential>("/api/v1/credentials/" + Uri.EscapeDataString(settings.Id!) + "/rotate", new { }).ConfigureAwait(false);
                if (replaced == null) return 1;
                if (settings.Json) WriteResponseJson(replaced);
                else TokenCreateCommand.Show(replaced);
                return 0;
            }

            CredentialRotation? rotation = await PostAsync<CredentialRotation>("/api/v1/credentials/rotate-issued-before-upgrade", new { }).ConfigureAwait(false);
            if (rotation == null) return 1;
            while (rotation.Remaining > 0)
            {
                CredentialRotation? more = await PostAsync<CredentialRotation>("/api/v1/credentials/rotate-issued-before-upgrade", new { }).ConfigureAwait(false);
                if (more == null) return 1;
                rotation.Rotated.AddRange(more.Rotated);
                rotation.Remaining = more.Rotated.Count == 0 ? 0 : more.Remaining;
            }

            if (settings.Json)
            {
                WriteResponseJson(rotation);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Replaced " + rotation.Rotated.Count + " token(s).[/] The old values no longer work.");
            foreach (Credential credential in rotation.Rotated)
                AnsiConsole.MarkupLine("  " + Markup.Escape(credential.Id) + "  " + Markup.Escape(credential.Name ?? "") + "  [dim]owner " + Markup.Escape(credential.UserId) + "[/]");
            if (rotation.Rotated.Count > 0) AnsiConsole.MarkupLine("[dim]Read a new value with: armada token reveal <id> --reason <text>[/]");
            return 0;
        }
    }
}
