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
    /// Pause, resume or wake a standing order; the command's name says which.
    /// </summary>
    [Description("Pause, resume or wake a standing order")]
    public class OrderActCommand : BaseCommand<OrderIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrderIdSettings settings, CancellationToken cancellationToken)
        {
            string path = "/api/v1/standing-orders/" + Uri.EscapeDataString(settings.Id.Trim()) + "/" + context.Name;
            StandingOrderActRequest body = new StandingOrderActRequest { Reason = settings.Reason };
            if (context.Name == "wake")
            {
                Wake? wake = await PostAsync<Wake>(path, body).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteResponseJson(wake);
                    return 0;
                }

                if (wake == null) return 1;
                AnsiConsole.MarkupLine("[green]Woke[/] " + Markup.Escape(settings.Id) + ": " + Markup.Escape(wake.Id) + " " + wake.State + (wake.Outcome.HasValue ? " " + wake.Outcome : ""));
                return 0;
            }

            StandingOrder? order = await PostAsync<StandingOrder>(path, body).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(order);
                return 0;
            }

            if (order == null) return 1;
            AnsiConsole.MarkupLine("[green]" + Markup.Escape(order.Id) + "[/] is " + order.State + (order.NextDueUtc.HasValue ? ", next due " + order.NextDueUtc.Value.ToString("yyyy-MM-dd HH:mm") + " UTC" : ""));
            return 0;
        }
    }
}
