namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List the linked channels and what each is for.
    /// </summary>
    [Description("List the linked channels and what each is for")]
    public class ChatLinkListCommand : ChatCommandBase<ChatLinkListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatLinkListSettings settings, CancellationToken cancellationToken)
        {
            ChatLinkEnumerateRequest query = new ChatLinkEnumerateRequest { ConnectionId = await ConnectionIdAsync(settings.Connection).ConfigureAwait(false), EmployeeId = await EmployeeIdAsync(settings.Employee).ConfigureAwait(false) };
            EnumerationResult<ChatLink>? page = await PostAsync<EnumerationResult<ChatLink>>(AppendPagination("/api/v1/chat/links/enumerate", settings), query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            bool filtered = settings.Connection != null || settings.Employee != null;
            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, filtered ? "No linked channel matches." : "No channel is linked.", filtered ? "Leave out the filters to see all." : "Link one with: armada chat link add <connection> <channel> --kind Office --employee <executive>")) return 0;
            EntityNames names = await ReadNamesAsync(page!.Objects.Select(l => l.EmployeeId)).ConfigureAwait(false);
            Table table = new Table();
            table.AddColumn(ListNotes.NamedColumn("Channel", page.Objects.Select(l => l.Id)));
            table.AddColumn("What it does");
            foreach (ChatLink link in page.Objects)
                table.AddRow(ListNotes.Named(ChatWords.Channel(OrganizationWords.English, link.ChannelId, link.ChannelName) + (link.Enabled ? "" : " (off)"), link.Id), Markup.Escape(ChatRendering.Sentence(link, names.Of(link.EmployeeId))));
            AnsiConsole.Write(table);
            ListNotes.WriteRest(page, "--max-results");
            return 0;
        }
    }
}
