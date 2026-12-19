namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Remove a peer.
    /// </summary>
    [Description("Remove a peer; its credential stops working at once")]
    public class PeerRemoveCommand : BaseCommand<PeerRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, PeerRemoveSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Remove peer " + settings.Peer.Trim() + "?",
                "Its credential stops working at once. The record of the tasks it sent stays.")) return 1;

            A2APeer? peer = await DeleteWithResultAsync<A2APeer>("/api/v1/a2a/peers/" + Uri.EscapeDataString(settings.Peer.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(peer);
                return peer == null ? 1 : 0;
            }

            if (peer == null) return 1;
            AnsiConsole.MarkupLine("[green]Removed[/] peer " + Markup.Escape(peer.Name) + " [dim]" + Markup.Escape(peer.Id) + "[/]");
            return 0;
        }
    }
}
