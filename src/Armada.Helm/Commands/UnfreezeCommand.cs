namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Release a freeze.
    /// </summary>
    [Description("Release a freeze, so that the work it holds starts again")]
    public class UnfreezeCommand : BaseCommand<UnfreezeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, UnfreezeSettings settings, CancellationToken cancellationToken)
        {
            Freeze? released = await PostAsync<Freeze>("/api/v1/freezes/" + Uri.EscapeDataString(settings.Id) + "/release", new FreezeReleaseRequest { Reason = settings.Reason, Limit = settings.Limit, Action = settings.Close ? FreezeReleaseActionEnum.CloseLineage : FreezeReleaseActionEnum.Release }).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(released);
            else AnsiConsole.MarkupLine("[green]Released:[/] " + Markup.Escape(settings.Id) + (settings.Close ? ". What was left of the lineage is cancelled, and the lineage is closed." : settings.Limit.HasValue ? ". The lineage goes on up to " + settings.Limit + "." : ". The work it held starts again."));
            return 0;
        }
    }
}
