namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Change a notification endpoint; an option left out is kept.
    /// </summary>
    [Description("Change a notification endpoint")]
    public class NotifyUpdateCommand : BaseCommand<NotifyUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, NotifyUpdateSettings settings, CancellationToken cancellationToken)
        {
            NotificationEndpointRequest request = NotifyRendering.Request(settings);
            request.Name = settings.Name;
            request.Url = settings.Url;
            request.Active = settings.Active;
            request.RotateSecret = settings.RotateSecret;
            NotificationEndpointWriteResult? result = await PutAsync<NotificationEndpointWriteResult>("/api/v1/notification-endpoints/" + Uri.EscapeDataString(settings.Id), request).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(result);
            else NotifyRendering.Write(result, "Updated");
            return result == null ? 1 : 0;
        }
    }
}
