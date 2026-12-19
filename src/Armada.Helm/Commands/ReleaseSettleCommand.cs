namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Say that the repositories a release left for you are updated
    /// </summary>
    [Description("Say that the repositories a release left for you are updated")]
    public class ReleaseSettleCommand : BaseCommand<ReleaseSettleSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseSettleSettings settings, CancellationToken cancellationToken)
        {
            Propagation? propagation = await PostAsync<Propagation>("/api/v1/propagations/" + Uri.EscapeDataString(settings.Propagation.Trim()) + "/settle", new object()).ConfigureAwait(false);
            if (propagation == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(propagation);
            else AnsiConsole.MarkupLine("[green]Settled[/] " + Markup.Escape(propagation.Id) + ". It no longer waits for you.");
            return 0;
        }
    }
}
