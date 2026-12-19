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
    /// End a release that is under way; what was published stays
    /// </summary>
    [Description("End a release that is under way; what was published stays")]
    public class ReleaseCancelCommand : BaseCommand<ReleaseStatusSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseStatusSettings settings, CancellationToken cancellationToken)
        {
            ReleaseRun? run = await PostAsync<ReleaseRun>("/api/v1/releases/" + Uri.EscapeDataString(settings.Release.Trim()) + "/cancel", new object()).ConfigureAwait(false);
            if (run == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(run);
            else ReleaseRendering.Write(run);
            return 0;
        }
    }
}
