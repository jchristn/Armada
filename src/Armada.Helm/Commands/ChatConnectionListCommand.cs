namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List the Slack workspaces and Teams bots Armada is connected to.
    /// </summary>
    [Description("List the Slack workspaces and Teams bots Armada is connected to")]
    public class ChatConnectionListCommand : ChatCommandBase<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<ChatConnection> connections = await EnumerateAllAsync<ChatConnection>("/api/v1/chat/connections/enumerate").ConfigureAwait(false) ?? new List<ChatConnection>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(connections);
                return 0;
            }

            if (ListNotes.WroteEmpty(connections.Count, "No chat service is connected yet.", "Connect one with: armada chat connection add <name> --provider Slack|Teams")) return 0;
            Table table = TableRenderer.CreateTable("Chat connections (" + connections.Count + ")", null);
            table.AddColumn(ListNotes.NamedColumn("Connection", connections.Select(c => c.Id)));
            table.AddColumn("Service");
            table.AddColumn("State");
            foreach (ChatConnection connection in connections)
                table.AddRow(ListNotes.Named(connection.Name, connection.Id), Markup.Escape(ChatWords.Provider(connection.Provider)), ChatRendering.State(connection));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
