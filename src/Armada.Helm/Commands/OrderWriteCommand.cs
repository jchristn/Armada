namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Create a standing order, or change one; the command's name says which.
    /// </summary>
    [Description("Create or update a standing order")]
    public class OrderWriteCommand : BaseCommand<OrderWriteSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrderWriteSettings settings, CancellationToken cancellationToken)
        {
            bool create = context.Name == "create";
            if (!create && String.IsNullOrWhiteSpace(settings.Id))
            {
                HelmConsole.Error.MarkupLine("[red]Name the order to update.[/] List them with: armada order list");
                return 1;
            }

            if (create && String.IsNullOrWhiteSpace(settings.Employee))
            {
                HelmConsole.Error.MarkupLine("[red]Name the employee that works the order:[/] --employee <name>. List them with: armada employee list");
                return 1;
            }

            StandingOrderRequest request = new StandingOrderRequest
            {
                EmployeeId = settings.Employee, Objective = settings.Objective, Title = settings.Title, Healthy = settings.Healthy, MayDo = settings.MayDo, EscalateTo = settings.EscalateTo,
                MinIntervalMinutes = settings.MinMinutes, MaxIntervalMinutes = settings.MaxMinutes, CronExpression = settings.Cron, TimeZone = settings.TimeZone,
                VesselId = settings.Vessel, Pipeline = settings.Pipeline, WorkEmployee = settings.WorkEmployee, WorkDuty = settings.WorkDuty, Instructions = settings.Instructions, Reason = settings.Reason
            };
            if (!String.IsNullOrWhiteSpace(settings.Cron)) request.Schedule = StandingOrderScheduleEnum.Cron;
            if (!String.IsNullOrWhiteSpace(settings.Vessel)) request.Action = StandingOrderActionEnum.Dispatch;
            request.CatchUp = BlackBoxCli.ParseEnum<WakeCatchUpEnum>("--catch-up", settings.CatchUp);
            if (create && settings.Draft) request.State = StandingOrderStateEnum.Draft;

            StandingOrder? order = create
                ? await PostAsync<StandingOrder>("/api/v1/standing-orders", request).ConfigureAwait(false)
                : await PutAsync<StandingOrder>("/api/v1/standing-orders/" + Uri.EscapeDataString(settings.Id!.Trim()), request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(order);
                return 0;
            }

            if (order == null) return 1;
            AnsiConsole.MarkupLine("[green]" + (create ? "Created" : "Updated") + "[/] " + Markup.Escape(order.Id) + " (" + order.State + ", revision " + order.Revision + ")"
                + (order.NextDueUtc.HasValue ? ", next due " + ListNotes.When(order.NextDueUtc) : ""));
            return 0;
        }
    }
}
