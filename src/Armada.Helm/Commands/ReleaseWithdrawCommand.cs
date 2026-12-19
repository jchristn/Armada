namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Propose to withdraw a published release
    /// </summary>
    [Description("Propose to withdraw a published release")]
    public class ReleaseWithdrawCommand : BaseCommand<ReleaseWithdrawSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseWithdrawSettings settings, CancellationToken cancellationToken)
        {
            ReleaseApproval? card = await PostAsync<ReleaseApproval>("/api/v1/releases/" + Uri.EscapeDataString(settings.Release.Trim()) + "/withdraw", new ReleaseWithdrawRequest { Reason = settings.Reason }).ConfigureAwait(false);
            if (card == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(card);
            else AnsiConsole.MarkupLine("[green]Asked[/] (" + card.Id + "). Nothing is withdrawn until a person approves it: armada release approve " + card.Id);
            return 0;
        }
    }
}
