namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
    using Armada.Tui.Widgets;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List what Armada posted, and why a post waits or was not delivered.
    /// </summary>
    [Description("List what Armada posted, and why a post waits or was not delivered")]
    public class ChatPostListCommand : ChatCommandBase<ChatPostListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatPostListSettings settings, CancellationToken cancellationToken)
        {
            ChatPostEnumerateRequest query = new ChatPostEnumerateRequest { ConnectionId = await ConnectionIdAsync(settings.Connection).ConfigureAwait(false), State = BlackBoxCli.ParseEnum<ChatPostStateEnum>("--state", settings.State) };
            EnumerationResult<ChatPost>? page = await PostAsync<EnumerationResult<ChatPost>>(AppendPagination("/api/v1/chat/posts/enumerate", settings), query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            bool filtered = settings.Connection != null || settings.State != null;
            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, filtered ? "No post matches." : "Nothing was posted yet.", filtered ? "Leave out the filters to see all." : "Try a channel with: armada chat link test <link>")) return 0;
            Dictionary<string, string> channels = await ChannelNamesAsync().ConfigureAwait(false);
            Table table = new Table();
            table.AddColumn(ListNotes.NamedColumn("Created", page!.Objects.Select(p => p.Id)));
            foreach (string column in new[] { "Channel", "State", "Text" }) table.AddColumn(column);
            foreach (ChatPost post in page.Objects)
            {
                string state = ChatWords.Post(post.State, post.ErrorCode, out StatusSeverityEnum severity);
                string channel = post.LinkId != null && channels.TryGetValue(post.LinkId, out string? known) ? known : ChatWords.Channel(OrganizationWords.English, post.ChannelId, null);
                table.AddRow(ListNotes.Named(ListNotes.When(post.CreatedUtc), post.Id), Markup.Escape(channel), ChatRendering.Colored(state, severity) + (String.IsNullOrEmpty(post.Error) || post.State == ChatPostStateEnum.Sent ? "" : "\n" + Markup.Escape(post.Error)), (String.IsNullOrEmpty(post.AuthorName) ? "" : "[bold]" + Markup.Escape(post.AuthorName) + ":[/] ") + Markup.Escape(ListNotes.Line(post.Text.Replace("**", "", StringComparison.Ordinal))));
            }

            AnsiConsole.Write(table);
            ListNotes.WriteRest(page, "--max-results");
            return 0;
        }
    }
}
