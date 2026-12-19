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

    /// <summary>
    /// List budgets.
    /// </summary>
    [Description("List the budgets people set, with how much is used")]
    public class BudgetListCommand : BaseCommand<BaseSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BaseSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Budget>? page = await PostAsync<EnumerationResult<Budget>>(AppendPagination("/api/v1/budgets/enumerate", settings), new BudgetEnumerateRequest()).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("No budgets. Armada limits nothing until you set one with [bold]armada budget set[/].");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "ID", "Counts", "Used", "Limit", "When used up", "Starts again (UTC)" }) table.AddColumn(column);
            foreach (Budget budget in page.Objects)
            {
                BudgetStatus? status = budget.Status;
                string used = status?.Used == null ? "not known" : (status.Estimated ? "about " : "") + BudgetText.Amount(budget.Measure, status.Used.Value);
                string limit = BudgetText.Amount(budget.Measure, budget.Limit) + " " + BudgetText.Period(budget.Period);
                string then = status?.FreezeId != null ? "[red]frozen[/] " + Markup.Escape(status.FreezeId) : status?.Reached == true ? budget.Action + " [gold1](used up)[/]" : budget.Action.ToString();
                table.AddRow(Markup.Escape(budget.Id), budget.Scope + (budget.ScopeId == null ? "" : " " + Markup.Escape(budget.ScopeId)), Markup.Escape(used), Markup.Escape(limit), then,
                    status?.PeriodEndUtc == null ? "never" : status.PeriodEndUtc.Value.ToString("yyyy-MM-dd HH:mm"));
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
