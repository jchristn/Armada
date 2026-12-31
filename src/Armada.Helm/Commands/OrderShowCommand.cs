namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show a standing order with its latest wakes.
    /// </summary>
    [Description("Show a standing order with its latest wakes")]
    public class OrderShowCommand : BaseCommand<OrderIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrderIdSettings settings, CancellationToken cancellationToken)
        {
            StandingOrderDetail? detail = await GetAsync<StandingOrderDetail>("/api/v1/standing-orders/" + Uri.EscapeDataString(settings.Id.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(detail);
                return 0;
            }

            if (detail == null) return 1;
            StandingOrder order = detail.Order;
            StandingOrderDefinition d = order.Definition;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(order.Id) + "[/] " + order.State + ": " + Markup.Escape(d.Title));
            AnsiConsole.MarkupLine("  Employee " + Markup.Escape(detail.EmployeeName ?? order.EmployeeId) + ", " + d.Action + ", " + Markup.Escape(OrderText.Schedule(order))
                + (order.Definition.Schedule == StandingOrderScheduleEnum.Interval ? " (" + OrderText.Interval(detail.MinIntervalMinutes) + " to " + OrderText.Interval(detail.MaxIntervalMinutes) + ")" : "") + ", catch-up " + d.CatchUp + ", revision " + order.Revision);
            AnsiConsole.MarkupLine("  Objective: " + Markup.Escape(d.Objective));
            if (d.Healthy != null) AnsiConsole.MarkupLine("  Healthy: " + Markup.Escape(d.Healthy));
            if (d.MayDo != null) AnsiConsole.MarkupLine("  May do: " + Markup.Escape(d.MayDo));
            if (d.Pipeline != null) AnsiConsole.MarkupLine("  Pipeline: " + Markup.Escape(d.Pipeline));
            if (d.WorkEmployeeId != null || d.WorkDuty != null)
                AnsiConsole.MarkupLine("  Work done by: " + Markup.Escape(OrderText.Worker((await ReadNamesAsync(new[] { d.WorkEmployeeId }).ConfigureAwait(false)).Of(d.WorkEmployeeId) ?? d.WorkEmployeeId, d.WorkDuty)));
            if (d.EscalateTo != null) AnsiConsole.MarkupLine("  Escalate to: " + Markup.Escape(d.EscalateTo));
            if (order.NextDueUtc.HasValue) AnsiConsole.MarkupLine("  Next wake " + ListNotes.When(order.NextDueUtc));
            if (order.IsHeld) AnsiConsole.MarkupLine("  [gold1]Held:[/] " + Markup.Escape(order.HeldCondition ?? "") + " [dim]Answer it in Needs You, or run: armada order resume " + Markup.Escape(order.Id) + "[/]");
            if (order.State == StandingOrderStateEnum.Paused) AnsiConsole.MarkupLine("  [gold1]Paused[/]" + (order.PausedReason == null ? "" : ": " + Markup.Escape(order.PausedReason)) + " [dim]Start it again with: armada order resume " + Markup.Escape(order.Id) + "[/]");
            if (detail.OpenWake != null) AnsiConsole.MarkupLine("  Running: " + Markup.Escape(detail.OpenWake.Id) + " " + detail.OpenWake.State);
            if (detail.RecentWakes.Count == 0) AnsiConsole.MarkupLine("  [dim]It has not woken yet.[/]");
            foreach (Wake wake in detail.RecentWakes)
                AnsiConsole.MarkupLine("  " + ListNotes.When(wake.EndedUtc ?? wake.CreatedUtc) + " " + (wake.Outcome.HasValue ? OrderText.Outcome(wake.Outcome.Value) : wake.State.ToString()) + " [dim]" + Markup.Escape(ListNotes.Line(wake.Summary, 200)) + "[/]");
            if (detail.RecentWakes.Count > 0) AnsiConsole.MarkupLine("  [dim]All of them: armada wake list --order " + Markup.Escape(order.Id) + "[/]");
            return 0;
        }
    }
}
