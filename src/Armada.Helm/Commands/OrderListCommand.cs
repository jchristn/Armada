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
            foreach (string column in new[] { "ID", "Employee", "State", "Schedule", "Next due (UTC)", "Last", "Title" }) table.AddColumn(column);
            foreach (StandingOrder order in page!.Objects)
            {
                table.AddRow(Markup.Escape(order.Id), Markup.Escape(order.EmployeeName ?? order.EmployeeId), order.State + (order.IsHeld ? " (held)" : ""), Markup.Escape(OrderText.Schedule(order)),
                    order.NextDueUtc?.ToString("yyyy-MM-dd HH:mm") ?? "", order.LastOutcome?.ToString() ?? "", Markup.Escape(order.Definition.Title));
            }

            AnsiConsole.Write(table);
            ListNotes.WriteRest(page, "--max-results");
            return 0;
        }
    }
}
