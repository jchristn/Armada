namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Show one trigger.
    /// </summary>
    [Description("Show a trigger")]
    public class TriggerShowCommand : BaseCommand<TriggerIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerIdSettings settings, CancellationToken cancellationToken)
        {
            Trigger? trigger = await GetAsync<Trigger>("/api/v1/triggers/" + Uri.EscapeDataString(settings.Name)).ConfigureAwait(false);
            if (trigger == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(trigger);
                return 0;
            }

            TriggerOutput.Write(trigger, null, GetBaseUrl(), (await ReadNamesAsync(new[] { trigger.EmployeeId }).ConfigureAwait(false)).Of(trigger.EmployeeId));
            return 0;
        }
    }
}
