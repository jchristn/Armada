namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Remove a peer.
    /// </summary>
    [Description("Remove a peer; its credential stops working at once")]
    public class PeerRemoveCommand : BaseCommand<PeerRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, PeerRemoveSettings settings, CancellationToken cancellationToken)
        {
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
