namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console.Cli;

    /// <summary>
    /// Try the stage again that a release stopped in; each registry is asked first, so nothing is pushed twice
    /// </summary>
    [Description("Try the stage again that a release stopped in; each registry is asked first, so nothing is pushed twice")]
    public class ReleaseRetryCommand : BaseCommand<ReleaseRetrySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseRetrySettings settings, CancellationToken cancellationToken)
        {
            ReleaseRun? run = await PostAsync<ReleaseRun>("/api/v1/releases/" + Uri.EscapeDataString(settings.Release.Trim()) + "/retry", new ReleaseResumeRequest { Accept = settings.Accept }).ConfigureAwait(false);
            if (run == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(run);
            else ReleaseRendering.Write(run);
            return 0;
        }
    }
}
