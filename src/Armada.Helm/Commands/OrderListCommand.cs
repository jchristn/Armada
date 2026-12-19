namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List standing orders.
    /// </summary>
    [Description("List standing orders")]
    public class OrderListCommand : BaseCommand<OrderListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrderListSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<StandingOrder>? page = await PostAsync<EnumerationResult<StandingOrder>>(AppendPagination("/api/v1/standing-orders/enumerate", settings),
                new StandingOrderEnumerateRequest { Status = settings.Status, EmployeeId = settings.Employee }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            bool filtered = settings.Status != null || settings.Employee != null;
            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, filtered ? "No standing order matches." : "No standing orders.", filtered ? "Leave out --status and --employee to see all." : "Create one with: armada order create --employee <name> --objective \"<text>\"")) return 0;

            Table table = new Table();
            table.AddColumn(ListNotes.NamedColumn("Order", page!.Objects.Select(o => o.Id)));
            foreach (string column in new[] { "Employee", "State", "Schedule", "Next due", "Last" }) table.AddColumn(column);
            foreach (StandingOrder order in page.Objects)
            {
                table.AddRow(ListNotes.Named(order.Definition.Title, order.Id), Markup.Escape(order.EmployeeName ?? order.EmployeeId), order.State + (order.IsHeld ? " (held)" : ""), Markup.Escape(OrderText.Schedule(order)),
                    ListNotes.When(order.NextDueUtc), order.LastOutcome?.ToString() ?? "");
            }

            AnsiConsole.Write(table);
            ListNotes.WriteRest(page, "--max-results");
            return 0;
        }
    }
}
