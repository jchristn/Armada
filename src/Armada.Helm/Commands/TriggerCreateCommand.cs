namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Create a trigger and print its signing secret once.
    /// </summary>
    [Description("Create a trigger")]
    public class TriggerCreateCommand : BaseCommand<TriggerOptionSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerOptionSettings settings, CancellationToken cancellationToken)
        {
            TriggerWriteResult? result = await PostAsync<TriggerWriteResult>("/api/v1/triggers", settings.ToRequest()).ConfigureAwait(false);
            if (result == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(result);
            else TriggerOutput.Write(result.Trigger, result.SigningSecret, GetBaseUrl(), (await ReadNamesAsync(new[] { result.Trigger.EmployeeId }).ConfigureAwait(false)).Of(result.Trigger.EmployeeId));
            if (!IsJsonMode(settings)) AnsiConsole.MarkupLine("[dim]See what a delivery would start: armada trigger test " + Markup.Escape(result.Trigger.Id) + "[/]");
            return 0;
        }
    }
}
