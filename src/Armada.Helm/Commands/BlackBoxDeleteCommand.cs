namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console.Cli;
    using Spectre.Console;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// <c>armada blackbox delete &lt;entryId...&gt;</c>: deletes entries and their objects (one id through
    /// <c>DELETE /api/v1/blackbox/{id}</c>, several through the bounded bulk route).
    /// </summary>
    [Description("Delete black box entries and their evidence")]
    public class BlackBoxDeleteCommand : BlackBoxCommandBase<BlackBoxDeleteSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BlackBoxDeleteSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.Ids.Length == 0)
            {
                Status("Error: name at least one entry id.");
                return 1;
            }

            if (!HelmConfirmation.Ask(settings.Yes, settings.Json, "Delete " + (settings.Ids.Length == 1 ? "black box entry " + settings.Ids[0] : settings.Ids.Length + " black box entries") + "?",
                "Their captured files, links and notes go too, and cannot be brought back.")) return 1;

            return await RunBlackBoxAsync(settings.Json, async client =>
            {
                BlackBoxDeleteResult? result = settings.Ids.Length == 1
                    ? await client.BlackBox.DeleteAsync(settings.Ids[0], cancellationToken).ConfigureAwait(false)
                    : await client.BlackBox.DeleteEntriesAsync(settings.Ids.Distinct(StringComparer.Ordinal).ToList(), cancellationToken).ConfigureAwait(false);
                if (settings.Json) WritePureJson(result);
                else if (result != null)
                    AnsiConsole.MarkupLine("[green]Deleted[/] " + result.Deleted + " of " + result.Requested + (result.Pending > 0 ? " [gold1](" + result.Pending + " pending)[/]" : "") + ", freed " + Markup.Escape(BlackBoxCli.Bytes(result.BytesFreed)) + ".");
                return 0;
            }).ConfigureAwait(false);
        }
    }
}
