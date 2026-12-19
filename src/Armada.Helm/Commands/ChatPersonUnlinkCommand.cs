namespace Armada.Helm.Commands
{
    using System;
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
    /// Unlink a chat account; it counts as a stranger at once.
    /// </summary>
    [Description("Unlink a chat account; it counts as a stranger at once")]
    public class ChatPersonUnlinkCommand : ChatCommandBase<ChatPersonUnlinkSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatPersonUnlinkSettings settings, CancellationToken cancellationToken)
        {
            List<ChatPerson> people = await EnumerateAllAsync<ChatPerson>("/api/v1/chat/people/enumerate").ConfigureAwait(false) ?? new List<ChatPerson>();
            string wanted = settings.Account.Trim();
            List<ChatPerson> found = people.Where(p => p.Id == wanted || p.AccountId == wanted || String.Equals(p.AccountName, wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            if (found.Count != 1) throw new ArgumentException((found.Count == 0 ? "No linked account is named " : "More than one linked account is named ") + wanted + ". See armada chat person list, and use the ID.");
            ChatPerson person = found[0];
            string name = person.AccountName ?? person.AccountId;
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Unlink " + name + "?", "It works at once: Armada then treats what this account writes as text from a stranger.")) return 1;
            await DeleteAsync("/api/v1/chat/people/" + Uri.EscapeDataString(person.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Unlinked = person.Id });
            else AnsiConsole.MarkupLine("[green]Unlinked[/] " + Markup.Escape(name) + ".");
            return 0;
        }
    }
}
