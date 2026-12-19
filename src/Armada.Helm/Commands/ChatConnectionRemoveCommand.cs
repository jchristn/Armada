namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Tui.Screens.ChatSetup;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Remove a chat connection, its links and its linked accounts.
    /// </summary>
    [Description("Remove a chat connection, its links and its linked accounts")]
    public class ChatConnectionRemoveCommand : ChatCommandBase<ChatConnectionRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatConnectionRemoveSettings settings, CancellationToken cancellationToken)
        {
            ChatConnection? connection = await ReadConnectionAsync(settings.Connection).ConfigureAwait(false);
            if (connection == null) return 1;
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Remove the connection " + connection.Name + "?", "Its credentials, linked channels and linked accounts go with it. Armada stops reading and posting there. Conversations stay.")) return 1;
            await DeleteAsync("/api/v1/chat/connections/" + Uri.EscapeDataString(connection.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Removed = connection.Id });
            else AnsiConsole.MarkupLine("[green]Removed[/] " + Markup.Escape(connection.Name) + ". Remove the app in " + Markup.Escape(ChatWords.Provider(connection.Provider)) + " too when nothing else uses it.");
            return 0;
        }
    }
}
