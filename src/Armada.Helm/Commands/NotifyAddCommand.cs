namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Create a notification endpoint and print its signing secret once.
    /// </summary>
    [Description("Add a notification endpoint")]
    public class NotifyAddCommand : BaseCommand<NotifyAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, NotifyAddSettings settings, CancellationToken cancellationToken)
        {
            NotificationEndpointRequest request = NotifyRendering.Request(settings);
            request.Name = settings.Name;
            request.Url = settings.Url;
            NotificationEndpointWriteResult? result = await PostAsync<NotificationEndpointWriteResult>("/api/v1/notification-endpoints", request).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(result);
            else NotifyRendering.Write(result, "Added");
            return result == null ? 1 : 0;
        }
    }
}
