namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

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
            if (result.Fire != null) AnsiConsole.MarkupLine("Fired: " + Markup.Escape(result.Fire.Id) + " " + result.Fire.Result + " " + Markup.Escape(result.Fire.ResultMessage ?? ""));
            return 0;
        }
    }
}
