namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Clear a budget.
    /// </summary>
    [Description("Remove a budget")]
    public class BudgetClearCommand : BaseCommand<BudgetClearSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BudgetClearSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Remove budget " + settings.Id + "?",
                "Spending is no longer held to it. A freeze that it placed stays until somebody releases it.")) return 1;

            Budget? budget = await DeleteWithResultAsync<Budget>("/api/v1/budgets/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(budget);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Cleared:[/] " + Markup.Escape(budget == null ? settings.Id : BudgetText.Line(budget)));
            if (budget?.Status?.FreezeId != null) AnsiConsole.MarkupLine("It had frozen the work, which still waits. " + MemberHints.Release(await ReadMemberAsync().ConfigureAwait(false), budget.Status.FreezeId));
            return 0;
        }
    }
}
