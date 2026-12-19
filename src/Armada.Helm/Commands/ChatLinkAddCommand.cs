namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Link a channel to an executive, a team, a piece of work or Needs You.
    /// </summary>
    [Description("Link a channel to an executive, a team, a piece of work or Needs You")]
    public class ChatLinkAddCommand : ChatCommandBase<ChatLinkAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatLinkAddSettings settings, CancellationToken cancellationToken)
        {
            ChatConnection? connection = await ReadConnectionAsync(settings.Connection).ConfigureAwait(false);
            if (connection == null) return 1;
            ChatLinkRequest request = await RequestAsync(settings).ConfigureAwait(false);
            request.ConnectionId = connection.Id;
            request.Kind = BlackBoxCli.ParseEnum<ChatLinkKindEnum>("--kind", settings.Kind) ?? throw new ArgumentException("--kind says what the channel is for: Office (talk to an executive), TeamFeed, Lineage or NeedsYou.");
            request.ChannelId = ChatChannelAddress.Read(connection.Provider, settings.Channel)
                ?? throw new ArgumentException("No channel is named by '" + settings.Channel + "'. Copy the channel's link in " + ChatWords.Provider(connection.Provider) + " and paste it, or write 'direct' for direct messages to the app.");
            ChatLink? created = await PostAsync<ChatLink>("/api/v1/chat/links", request).ConfigureAwait(false);
            if (created == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(created);
                return 0;
            }

            EntityNames names = await ReadNamesAsync(new[] { created.EmployeeId }).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[green]Linked[/] " + Markup.Escape(ChatWords.Channel(OrganizationWords.English, created.ChannelId, created.ChannelName)) + " (" + created.Id + "): " + Markup.Escape(ChatRendering.Sentence(created, names.Of(created.EmployeeId))));
            ChatRendering.WriteOutside(created);
            if (created.ChannelId != ChatLink.Direct) AnsiConsole.MarkupLine("Invite the app into the channel, then try it: [green]armada chat link test " + created.Id + "[/]");
            return 0;
        }
    }
}
