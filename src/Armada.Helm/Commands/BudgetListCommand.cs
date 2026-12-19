namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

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

            EntityNames names = await ReadNamesAsync(page.Objects.Select(b => b.ScopeId)).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId(null, "For", "Used", "When used up", "ID");
            foreach (Budget budget in page.Objects)
            {
                BudgetStatus? status = budget.Status;
                string used = status?.Used == null ? "not known" : (status.Estimated ? "about " : "") + BudgetText.Amount(budget.Measure, status.Used.Value);
                string limit = BudgetText.Amount(budget.Measure, budget.Limit) + " " + BudgetText.Period(budget.Period);
                string then = status?.FreezeId != null ? "[red]Frozen[/]" : OrganizationWords.Say(budget.Action) + (status?.Reached == true ? "\n[gold1]used up[/]" : "");
                table.AddRow(OrganizationWords.Say(budget.Scope) + (budget.ScopeId == null ? "" : " " + Markup.Escape(names.Of(budget.ScopeId)!)), Markup.Escape(used) + "\n[dim]of " + Markup.Escape(limit) + "[/]",
                    then + (status?.PeriodEndUtc == null ? "" : "\n[dim]starts again " + OrganizationWords.Time(status.PeriodEndUtc.Value) + "[/]"), Markup.Escape(budget.Id));
            }

            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            List<Budget> frozen = page.Objects.Where(b => b.Status?.FreezeId != null).ToList();
            UserMaster? member = frozen.Count == 0 ? null : await ReadMemberAsync().ConfigureAwait(false);
            foreach (Budget budget in frozen)
                AnsiConsole.MarkupLine("[bold]" + Markup.Escape(budget.Id) + "[/] froze its work. " + MemberHints.Release(member, budget.Status!.FreezeId!));
            return 0;
        }
    }
}
