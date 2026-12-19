namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Test a trigger with a sample payload: what it would start, for whom and with which authority.
    /// </summary>
    [Description("Test a trigger with a sample payload")]
    public class TriggerTestCommand : BaseCommand<TriggerTestSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerTestSettings settings, CancellationToken cancellationToken)
        {
            string? payload = settings.PayloadFile == null ? null : await File.ReadAllTextAsync(settings.PayloadFile, cancellationToken).ConfigureAwait(false);
            TriggerTestRequest request = new TriggerTestRequest { Payload = payload, EventName = settings.EventName, Fire = settings.Fire };
            TriggerTestResult? result = await PostAsync<TriggerTestResult>("/api/v1/triggers/" + Uri.EscapeDataString(settings.Name) + "/test", request).ConfigureAwait(false);
            if (result == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(result);
                return 0;
            }

            AnsiConsole.MarkupLine("[bold]" + result.Outcome + "[/] " + Markup.Escape(result.Explanation));
            if (result.ObjectiveTitle != null) AnsiConsole.MarkupLine("  Backlog item: " + Markup.Escape(result.ObjectiveTitle) + " [dim](" + Markup.Escape(String.Join(", ", new[] { result.ObjectiveSourceId, result.ObjectiveKind?.ToString(), result.ObjectivePriority?.ToString() }.Where(p => !String.IsNullOrEmpty(p)))) + ")[/]");
            if (!String.IsNullOrWhiteSpace(result.Delivered))
            {
                AnsiConsole.MarkupLine("What the employee would read:");
                AnsiConsole.WriteLine();
                AnsiConsole.WriteLine(result.Delivered);
                AnsiConsole.WriteLine();
            }

            if (result.Fire == null && result.WouldStart != null) AnsiConsole.MarkupLine("[dim]Nothing was started. Add --fire to start it for real.[/]");
            if (result.Fire != null) AnsiConsole.MarkupLine("Fired: " + Markup.Escape(result.Fire.Id) + " " + result.Fire.Result + " " + Markup.Escape(result.Fire.ResultMessage ?? ""));
            return 0;
        }
    }
}
