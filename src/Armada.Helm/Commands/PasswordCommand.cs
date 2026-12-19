namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Change the password of the signed-in person.
    /// </summary>
    [Description("Change your password (ends your other sessions)")]
    public class PasswordCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            string? current = HelmSecretInput.Read("Current password:");
            string? next = current == null ? null : HelmSecretInput.Read("New password:");
            string? again = next == null ? null : HelmSecretInput.Read("Confirm new password:");
            if (current == null || next == null || again == null) return 1;
            if (next.Length < PasswordChangeRequest.MinimumLength)
            {
                HelmConsole.Error.MarkupLine("[red]The new password must be at least " + PasswordChangeRequest.MinimumLength + " characters.[/]");
                return 1;
            }

            if (!String.Equals(next, again, StringComparison.Ordinal))
            {
                HelmConsole.Error.MarkupLine("[red]The new passwords do not match.[/]");
                return 1;
            }

            await PutAsync<WhoAmIResult>("/api/v1/account/password", new PasswordChangeRequest { CurrentPassword = current, NewPassword = next }).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[green]Your password is changed[/], and your other sessions are ended.");
            return 0;
        }
    }
}
