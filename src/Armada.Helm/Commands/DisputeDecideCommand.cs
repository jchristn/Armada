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

    /// <summary>
    /// Decide a dispute.
    /// </summary>
    [Description("Decide a finding two employees disagree about")]
    public class DisputeDecideCommand : BaseCommand<DisputeDecideSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, DisputeDecideSettings settings, CancellationToken cancellationToken)
        {
            if (!Enum.TryParse(settings.Decision.Trim().Replace("-", "").Replace("_", ""), true, out DisputeDecisionEnum decision) || decision == DisputeDecisionEnum.Escalate || !Enum.IsDefined(decision))
                throw new ArgumentException("The decision must be uphold, overrule, amend-plan or amend-specification.");
            if (String.IsNullOrWhiteSpace(settings.Reason)) throw new ArgumentException("Say why with --reason. Both employees read it.");
            Dispute? decided = await PostAsync<Dispute>("/api/v1/disputes/" + Uri.EscapeDataString(settings.Id.Trim()) + "/decide", new DisputeDecisionRequest { Decision = decision, Reason = settings.Reason }).ConfigureAwait(false);
            if (decided == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(decided);
            else AnsiConsole.MarkupLine("[green]Decided:[/] " + decided.Decision + ". Both employees are bound by it.");
            return 0;
        }
    }
}
