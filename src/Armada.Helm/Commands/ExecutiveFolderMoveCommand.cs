namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Tui.Ask.Folders;

    /// <summary>
    /// Move conversations into a folder, within it, or out of it.
    /// </summary>
    [Description("Move conversations into a folder, within it, or out of it")]
    public class ExecutiveFolderMoveCommand : ExecutiveCommandBase<ExecutiveFolderMoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveFolderMoveSettings settings, CancellationToken cancellationToken)
        {
            bool into = !String.IsNullOrWhiteSpace(settings.To);
            bool before = !String.IsNullOrWhiteSpace(settings.Before);
            if (into == settings.Out) throw new ArgumentException("Give --to <folder> to file the conversations, or --out to take them out of their folder.");
            if (before && settings.Last) throw new ArgumentException("Give --before or --last, not both.");
            if (settings.Out && (before || settings.Last)) throw new ArgumentException("--before and --last are places in a folder. Outside folders, conversations stand by date.");

            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            ConversationFolder? folder = null;
            string path = "";
            if (into)
            {
                List<ConversationFolder> folders = await ReadFoldersAsync(executive).ConfigureAwait(false);
                folder = ConversationFolderFinder.Find(folders, settings.To!, executive);
                path = ConversationFolderLogic.FolderPath(folders, folder.Id);
            }

            // A folder that is null has to be sent, and the commands leave out null properties.
            Dictionary<string, object?> request = new Dictionary<string, object?>
            {
                [nameof(ConversationMoveRequest.ConversationIds)] = settings.Conversations.Select(id => id.Trim()).ToList(),
                [nameof(ConversationMoveRequest.FolderId)] = folder?.Id
            };
            if (before || settings.Last) request[nameof(ConversationMoveRequest.BeforeConversationId)] = before ? settings.Before!.Trim() : "";
            ConversationMoveResult? result = await PostAsync<ConversationMoveResult>("/api/v1/conversations/move", request).ConfigureAwait(false);
            if (result == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(result);
            else AnsiConsole.MarkupLine(folder != null ? "[green]Moved to[/] [bold]" + Markup.Escape(path) + "[/]." : "[green]Taken out of the folder.[/]");
            return 0;
        }
    }
}
