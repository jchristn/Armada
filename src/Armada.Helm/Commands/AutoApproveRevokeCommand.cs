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
    /// Revoke a standing approval. No password is asked.
    /// </summary>
    [Description("Stop approving these requests at once; they wait for a person again")]
    public class AutoApproveRevokeCommand : BaseCommand<AutoApproveRevokeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AutoApproveRevokeSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Revoke auto-approve " + settings.Id + "?",
                "From now on these requests wait for a person again. What it already approved stays done.")) return 1;
            StandingApproval? revoked = await DeleteWithResultAsync<StandingApproval>("/api/v1/standing-approvals/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(revoked);
            else AnsiConsole.MarkupLine("[green]Revoked.[/] These requests wait for a person in Needs You again.");
            return 0;
        }
    }
}
