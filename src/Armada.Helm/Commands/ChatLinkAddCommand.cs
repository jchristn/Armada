namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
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
            ChatChannelCheck? check = await PostAsync<ChatChannelCheck>("/api/v1/chat/connections/" + Uri.EscapeDataString(connection.Id) + "/check-channel", new ChatChannelCheckRequest { ChannelId = settings.Channel }).ConfigureAwait(false);
            if (check == null) return 1;
            if (check.LinkId != null) throw new ArgumentException(check.Message + " It is " + check.LinkId + ".");
            if (!check.Ready && !IsJsonMode(settings)) HelmConsole.Error.MarkupLine("[gold1]" + Markup.Escape(check.Message) + "[/]");
            request.ChannelId = check.ChannelId;
            request.HasOutsidePeople ??= check.HasOutsidePeople;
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
            AnsiConsole.MarkupLine("Try it: [green]armada chat link test " + created.Id + "[/]");
            return 0;
        }
    }
}
