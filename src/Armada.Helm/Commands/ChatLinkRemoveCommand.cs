namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Remove the link of a channel.
    /// </summary>
    [Description("Remove the link of a channel")]
    public class ChatLinkRemoveCommand : ChatCommandBase<ChatLinkRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatLinkRemoveSettings settings, CancellationToken cancellationToken)
        {
            ChatLink? link = await ReadLinkAsync(settings.Link).ConfigureAwait(false);
            if (link == null) return 1;
            string name = ChatWords.Channel(OrganizationWords.English, link.ChannelId, link.ChannelName);
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Remove the link of " + name + "?", "Armada stops reading and posting there. Conversations stay.")) return 1;
            await DeleteAsync("/api/v1/chat/links/" + Uri.EscapeDataString(link.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Removed = link.Id });
            else AnsiConsole.MarkupLine("[green]Removed[/] the link of " + Markup.Escape(name) + ".");
            return 0;
        }
    }
}
