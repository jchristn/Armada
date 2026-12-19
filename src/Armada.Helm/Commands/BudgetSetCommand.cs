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
    using Armada.Core.Services;

    /// <summary>
    /// Set a budget, or change the one that is there.
    /// </summary>
    [Description("Set a budget, or change the limit of one that is there")]
    public class BudgetSetCommand : BaseCommand<BudgetSetSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BudgetSetSettings settings, CancellationToken cancellationToken)
        {
            Budget? budget = await PostAsync<Budget>("/api/v1/budgets", new BudgetRequest
            {
                Scope = settings.Scope,
                ScopeId = settings.Id,
                Measure = settings.Tokens != null ? BudgetMeasureEnum.Tokens : settings.Cost != null ? BudgetMeasureEnum.Cost : BudgetMeasureEnum.Allowance,
                Limit = settings.Tokens ?? settings.Cost ?? settings.Allowance,
                LoginId = settings.Login,
                Period = settings.Period,
                Action = settings.Action,
                Reason = settings.Reason
            }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(budget);
                return 0;
            }

            if (budget == null) return 1;
            AnsiConsole.MarkupLine("[green]Set:[/] " + Markup.Escape(BudgetText.Line(budget)) + " [dim](" + Markup.Escape(budget.Id) + ")[/]");
            AnsiConsole.MarkupLine("  " + (budget.Action == BudgetActionEnum.Freeze ? "When it is used up, the work waits until a person releases the freeze." : "When it is used up, you get one notice and work goes on."));
            if (budget.Status?.Note != null) AnsiConsole.MarkupLine("  [dim]" + Markup.Escape(budget.Status.Note) + "[/]");
            return 0;
        }
    }
}
