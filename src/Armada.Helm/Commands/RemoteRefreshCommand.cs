namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Refresh a remote employee's Agent Card.
    /// </summary>
    [Description("Fetch a remote employee's Agent Card now, and show its changes")]
    public class RemoteRefreshCommand : BaseCommand<RemoteEmployeeCommandSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RemoteEmployeeCommandSettings settings, CancellationToken cancellationToken)
        {
            RemoteEmployee? remote = await PostAsync<RemoteEmployee>("/api/v1/remote-employees/" + Uri.EscapeDataString(settings.Employee.Trim()) + "/refresh", new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(remote);
                return remote == null ? 1 : 0;
            }

            if (remote == null) return 1;
            RemoteCommandText.Write("Refreshed", remote);
            return 0;
        }
    }
}
