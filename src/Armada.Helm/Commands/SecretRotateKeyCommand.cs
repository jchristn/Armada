namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Change the master key that encrypts the vault.
    /// </summary>
    [Description("Change the master key")]
    public class SecretRotateKeyCommand : BaseCommand<SecretRotateKeySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretRotateKeySettings settings, CancellationToken cancellationToken)
        {
            if (!settings.Yes)
            {
                HelmConsole.Error.MarkupLine("[gold1]Database backups you already have can be read only with the key they were made under, and this discards it.[/] Run again with --yes, and back up again afterwards.");
                return 1;
            }

            MasterKeyChange? change = await PostAsync<MasterKeyChange>("/api/v1/vault/rotate-key", new { }).ConfigureAwait(false);
            if (change == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(change);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]The master key changed.[/] Encrypted again: " + change.Secrets + " secret(s), " + change.Tokens + " token(s). The new key is in " + Markup.Escape(change.Location) + ".");
            if (change.Unreadable > 0) AnsiConsole.MarkupLine("[gold1]" + change.Unreadable + " stored value(s) could not be read before the change and still cannot. Write them again.[/]");
            AnsiConsole.MarkupLine("Back up the database now. Older backups need the key that is gone.");
            return 0;
        }
    }
}
