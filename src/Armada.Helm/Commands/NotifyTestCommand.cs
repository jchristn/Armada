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
    /// Send one signed test event to a notification endpoint now.
    /// </summary>
    [Description("Send a test event to a notification endpoint")]
    public class NotifyTestCommand : BaseCommand<NotifyIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, NotifyIdSettings settings, CancellationToken cancellationToken)
        {
            NotificationTestResult? result = await PostAsync<NotificationTestResult>("/api/v1/notification-endpoints/" + Uri.EscapeDataString(settings.Id) + "/test", new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(result);
                return result?.Delivery.State == NotificationDeliveryStateEnum.Delivered ? 0 : 1;
            }

            if (result == null) return 1;
            NotificationDelivery delivery = result.Delivery;
            bool delivered = delivery.State == NotificationDeliveryStateEnum.Delivered;
            string detail = (delivery.StatusCode.HasValue ? "HTTP " + delivery.StatusCode.Value : "no answer") + (String.IsNullOrEmpty(delivery.Error) ? "" : ": " + delivery.Error);
            AnsiConsole.MarkupLine((delivered ? "[green]Delivered[/] " : "[red]" + delivery.State + "[/] ") + Markup.Escape(detail + " (" + delivery.Id + ")"));
            return delivered ? 0 : 1;
        }
    }
}
