namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Post a short test in a linked channel and say whether it arrived.
    /// </summary>
    [Description("Post a short test in a linked channel and say whether it arrived")]
    public class ChatLinkTestCommand : ChatCommandBase<ChatLinkIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatLinkIdSettings settings, CancellationToken cancellationToken)
        {
            ChatLink? link = await ReadLinkAsync(settings.Link).ConfigureAwait(false);
            if (link == null) return 1;
            ChatPost? post = await PostAsync<ChatPost>("/api/v1/chat/links/" + Uri.EscapeDataString(link.Id) + "/test", new { }).ConfigureAwait(false);
            for (int waited = 0; post != null && waited < PatienceSeconds && post.State != ChatPostStateEnum.Sent && post.State != ChatPostStateEnum.Undelivered; waited++)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
                EnumerationResult<ChatPost>? page = await PostAsync<EnumerationResult<ChatPost>>("/api/v1/chat/posts/enumerate", new ChatPostEnumerateRequest { ConnectionId = link.ConnectionId, MaxResults = 100 }).ConfigureAwait(false);
                string id = post.Id;
                post = page?.Objects.FirstOrDefault(p => p.Id == id) ?? post;
            }

            if (IsJsonMode(settings))
            {
                WriteResponseJson(post);
                return post?.State == ChatPostStateEnum.Sent ? 0 : 1;
            }

            if (post == null) return 1;
            string channel = Markup.Escape(ChatWords.Channel(OrganizationWords.English, link.ChannelId, link.ChannelName));
            if (post.State == ChatPostStateEnum.Sent) AnsiConsole.MarkupLine("[green]Sent.[/] The test message is in " + channel + ".");
            else if (post.State == ChatPostStateEnum.Undelivered) AnsiConsole.MarkupLine("[red]Not delivered.[/] " + Markup.Escape(post.Error ?? ""));
            else AnsiConsole.MarkupLine("[gold1]Not sent yet.[/] " + Markup.Escape(post.Error ?? "Armada keeps trying.") + " Look again with: armada chat post list");
            return post.State == ChatPostStateEnum.Sent ? 0 : 1;
        }
    }
}
