namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Store a secret in the vault, or replace its value. The value never comes from an argument, so it stays out of the
    /// shell's history.
    /// </summary>
    [Description("Store a secret in the vault")]
    public class SecretAddCommand : BaseCommand<SecretAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretAddSettings settings, CancellationToken cancellationToken)
        {
            SecretKindEnum? kind = null;
            if (!String.IsNullOrWhiteSpace(settings.Kind))
            {
                if (!Enum.TryParse(settings.Kind.Trim(), true, out SecretKindEnum parsed) || !Enum.IsDefined(parsed))
                {
                    HelmConsole.Error.MarkupLine("[red]Unknown kind.[/] Use " + String.Join(", ", Enum.GetNames<SecretKindEnum>()) + ".");
                    return 1;
                }

                kind = parsed;
            }

            string? value = await ReadValueAsync(settings, cancellationToken).ConfigureAwait(false);
            if (String.IsNullOrEmpty(value))
            {
                HelmConsole.Error.MarkupLine("[red]No value.[/] Pipe it in, use --from-file <path>, or type it when asked.");
                return 1;
            }

            SecretWriteRequest body = new SecretWriteRequest { Name = settings.Name, Kind = kind, Description = settings.Description, Value = value };
            Secret? secret = settings.Replace
                ? await PutAsync<Secret>("/api/v1/secrets/" + Uri.EscapeDataString(settings.Name), new SecretWriteRequest { Description = settings.Description, Value = value, Kind = kind }).ConfigureAwait(false)
                : await PostAsync<Secret>("/api/v1/secrets", body).ConfigureAwait(false);
            if (secret == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(secret);
            else AnsiConsole.MarkupLine("[green]" + (settings.Replace ? "Replaced the value of" : "Stored") + "[/] [bold]" + Markup.Escape(secret.Name) + "[/] [dim](" + Markup.Escape(secret.Id) + ", " + secret.Kind + ")[/]");
            return 0;
        }

        private static async Task<string?> ReadValueAsync(SecretAddSettings settings, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(settings.FromFile)) return await File.ReadAllTextAsync(settings.FromFile, token).ConfigureAwait(false);
            if (Console.IsInputRedirected)
            {
                string text = await Console.In.ReadToEndAsync(token).ConfigureAwait(false);
                if (text.EndsWith("\r\n", StringComparison.Ordinal)) return text.Substring(0, text.Length - 2);
                return text.EndsWith('\n') ? text.Substring(0, text.Length - 1) : text;
            }

            return HelmSecretInput.Read("Value of " + settings.Name + ":");
        }
    }
}
