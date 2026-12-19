namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Replace the value of a secret. The old value is gone, and so is its expiry unless a new one is given.
    /// </summary>
    [Description("Replace the value of a secret")]
    public class SecretReplaceCommand : BaseCommand<SecretValueSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretValueSettings settings, CancellationToken cancellationToken)
        {
            SecretWriteRequest body = new SecretWriteRequest { Description = settings.Description };
            if (!SecretInput.TryReadExpiry(settings.Expires, out DateTime? expires)) return 1;
            body.ExpiresUtc = expires;
            body.Value = await SecretInput.ReadValueAsync(settings, cancellationToken).ConfigureAwait(false);
            if (body.Value == null) return 1;
            Secret? secret = await PutAsync<Secret>("/api/v1/secrets/" + Uri.EscapeDataString(settings.Name), body).ConfigureAwait(false);
            if (secret == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(secret);
            else AnsiConsole.MarkupLine("[green]Replaced the value of[/] [bold]" + Markup.Escape(secret.Name) + "[/] [dim](" + Markup.Escape(secret.Id) + ", " + (secret.ExpiresUtc == null ? "no expiry" : "expires " + secret.ExpiresUtc.Value.ToString("yyyy-MM-dd")) + ")[/]");
            return 0;
        }
    }
}
