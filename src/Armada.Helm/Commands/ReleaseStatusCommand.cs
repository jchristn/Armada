namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show how a release stands
    /// </summary>
    [Description("Show how a release stands")]
    public class ReleaseStatusCommand : BaseCommand<ReleaseStatusSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseStatusSettings settings, CancellationToken cancellationToken)
        {
            ReleaseRun? run = await GetAsync<ReleaseRun>("/api/v1/releases/" + Uri.EscapeDataString(settings.Release.Trim()) + "/run").ConfigureAwait(false);
            if (run == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(run);
            else ReleaseRendering.Write(run);
            return 0;
        }
    }
}
