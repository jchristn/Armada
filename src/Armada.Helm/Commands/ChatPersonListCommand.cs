namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List which chat account acts as which person: your own, and for an administrator all.
    /// </summary>
    [Description("List which chat account acts as which person: your own, and for an administrator all")]
    public class ChatPersonListCommand : ChatCommandBase<ChatPersonListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatPersonListSettings settings, CancellationToken cancellationToken)
        {
            ChatPersonEnumerateRequest query = new ChatPersonEnumerateRequest { ConnectionId = await ConnectionIdAsync(settings.Connection).ConfigureAwait(false) };
            EnumerationResult<ChatPerson>? page = await PostAsync<EnumerationResult<ChatPerson>>(AppendPagination("/api/v1/chat/people/enumerate", settings), query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, "No chat account is linked.", "Link yours with: armada chat person link <connection>. Until then, Armada treats what you write there as text from a stranger.")) return 0;
            EntityNames names = await ReadNamesAsync(page!.Objects.Select(p => p.UserId)).ConfigureAwait(false);
            Dictionary<string, string> connections = await ConnectionNamesAsync().ConfigureAwait(false);
            Table table = new Table();
            table.AddColumn(ListNotes.NamedColumn("Account", page.Objects.Select(p => p.Id)));
            foreach (string column in new[] { "Connection", "Acts as", "Last seen" }) table.AddColumn(column);
            foreach (ChatPerson person in page.Objects)
                table.AddRow(ListNotes.Named(person.AccountName ?? person.AccountId, person.Id), Markup.Escape(connections.TryGetValue(person.ConnectionId, out string? name) ? name : person.ConnectionId), Markup.Escape(names.Of(person.UserId) ?? person.UserId), person.LastSeenUtc.HasValue ? ListNotes.When(person.LastSeenUtc) : "never");
            AnsiConsole.Write(table);
            ListNotes.WriteRest(page, "--max-results");
            return 0;
        }
    }
}
