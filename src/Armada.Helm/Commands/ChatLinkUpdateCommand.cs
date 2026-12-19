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
    /// Change a linked channel, or turn it on or off.
    /// </summary>
    [Description("Change a linked channel, or turn it on or off")]
    public class ChatLinkUpdateCommand : ChatCommandBase<ChatLinkUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatLinkUpdateSettings settings, CancellationToken cancellationToken)
        {
            ChatLink? link = await ReadLinkAsync(settings.Link).ConfigureAwait(false);
            if (link == null) return 1;
            ChatLinkRequest request = await RequestAsync(settings).ConfigureAwait(false);
            request.Enabled = settings.Enabled;
            ChatLink? updated = await PutAsync<ChatLink>("/api/v1/chat/links/" + Uri.EscapeDataString(link.Id), request).ConfigureAwait(false);
            if (updated == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(updated);
                return 0;
            }

            EntityNames names = await ReadNamesAsync(new[] { updated.EmployeeId }).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[green]Changed[/] " + Markup.Escape(ChatWords.Channel(OrganizationWords.English, updated.ChannelId, updated.ChannelName)) + ": " + Markup.Escape(ChatRendering.Sentence(updated, names.Of(updated.EmployeeId))));
            ChatRendering.WriteOutside(updated);
            return 0;
        }
    }
}
