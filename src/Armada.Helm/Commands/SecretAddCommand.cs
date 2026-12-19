namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Store a secret in the vault, or the reference to one that lives on a Harbor or with a provider. A value never comes from an
    /// argument, so it stays out of the shell's history.
    /// </summary>
    [Description("Store a secret in the vault")]
    public class SecretAddCommand : BaseCommand<SecretAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretAddSettings settings, CancellationToken cancellationToken)
        {
            if (!TryRead(settings.Kind, "kind", out SecretKindEnum? kind) || !TryRead(settings.Provider, "provider", out SecretProviderEnum? provider)) return 1;
            if (!SecretInput.TryReadExpiry(settings.Expires, out DateTime? expires)) return 1;
            string? harbor = String.IsNullOrWhiteSpace(settings.Harbor) ? null : settings.Harbor.Trim();
            bool here = settings.Replace || (harbor == null && (provider ?? SecretProviderEnum.Stored) == SecretProviderEnum.Stored);
            if (!here && !String.IsNullOrWhiteSpace(settings.FromFile))
            {
                HelmConsole.Error.MarkupLine("[red]The Admiral takes no value for this secret.[/] " + (harbor == null ? "Its provider holds it." : "Enter it on that computer."));
                return 1;
            }

            string? value = here ? await SecretInput.ReadValueAsync(settings, cancellationToken).ConfigureAwait(false) : null;
            if (here && value == null) return 1;
            Secret? secret = settings.Replace
                ? await PutAsync<Secret>("/api/v1/secrets/" + Uri.EscapeDataString(settings.Name), new SecretWriteRequest { Description = settings.Description, Value = value, Kind = kind, ExpiresUtc = expires }).ConfigureAwait(false)
                : await PostAsync<Secret>("/api/v1/secrets", new SecretWriteRequest
                {
                    Name = settings.Name, Kind = kind, Description = settings.Description, Value = value, HarborId = harbor, Provider = provider,
                    ReferenceKey = settings.Key, ReferenceField = settings.Field, ExpiresUtc = expires
                }).ConfigureAwait(false);
            if (secret == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(secret);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]" + (settings.Replace ? "Replaced the value of" : "Stored") + "[/] [bold]" + Markup.Escape(secret.Name) + "[/] [dim](" + Markup.Escape(secret.Id) + ", " + secret.Kind + ")[/]");
            if (secret.Location == Secret.LocationHarbor)
                AnsiConsole.MarkupLine("It has no value yet. Enter it on the computer of " + Markup.Escape(secret.HarborId ?? "") + ": in the Harbor app under Secrets, or with [green]armada-harbor --set-secret " + Markup.Escape(secret.Name) + "[/].");
            return 0;
        }

        private static bool TryRead<TEnum>(string? text, string what, out TEnum? value) where TEnum : struct, Enum
        {
            value = null;
            if (String.IsNullOrWhiteSpace(text)) return true;
            if (Enum.TryParse(text.Trim(), true, out TEnum parsed) && Enum.IsDefined(parsed))
            {
                value = parsed;
                return true;
            }

            HelmConsole.Error.MarkupLine("[red]Unknown " + what + ".[/] Use " + String.Join(", ", Enum.GetNames<TEnum>()) + ".");
            return false;
        }
    }
}
