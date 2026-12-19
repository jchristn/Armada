namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Change a trigger, turn it on or off, or rotate its signing secret.
    /// </summary>
    [Description("Change a trigger")]
    public class TriggerUpdateCommand : BaseCommand<TriggerUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerUpdateSettings settings, CancellationToken cancellationToken)
        {
            TriggerWriteRequest request = settings.ToRequest();
            if (settings.Enable && settings.Disable) throw new ArgumentException("Give --enable or --disable, not both.");
            if (settings.Enable) request.Enabled = true;
            if (settings.Disable) request.Enabled = false;
            request.RotateSecret = settings.RotateSecret;
            TriggerWriteResult? result = await PutAsync<TriggerWriteResult>("/api/v1/triggers/" + Uri.EscapeDataString(settings.Name), request).ConfigureAwait(false);
            if (result == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(result);
            else TriggerOutput.Write(result.Trigger, result.SigningSecret, GetBaseUrl(), (await ReadNamesAsync(new[] { result.Trigger.EmployeeId }).ConfigureAwait(false)).Of(result.Trigger.EmployeeId));
            return 0;
        }
    }
}
