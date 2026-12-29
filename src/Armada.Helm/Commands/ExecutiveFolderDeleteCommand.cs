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
    /// Delete a conversation folder with everything in it, or only the folder.
    /// </summary>
    [Description("Delete a folder with everything in it, or with --keep-conversations only the folder")]
    public class ExecutiveFolderDeleteCommand : ExecutiveCommandBase<ExecutiveFolderDeleteSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveFolderDeleteSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            List<ConversationFolder> folders = await ReadFoldersAsync(executive).ConfigureAwait(false);
            ConversationFolder folder = ConversationFolderFinder.Find(folders, settings.Folder, executive);
            string path = ConversationFolderLogic.FolderPath(folders, folder.Id);
            bool json = IsJsonMode(settings);
            if (!HelmConfirmation.Ask(settings.Yes, json, "Delete the folder \"" + path + "\"?", Effect(folder, settings.KeepConversations))) return 1;

            string route = PathOfFolder(folder) + (settings.KeepConversations ? "?keepConversations=true" : "");
            ConversationFolderDeleteResult result = await ConversationFolderLogic.DeleteWholeFolderAsync(
                () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return DeleteWithResultAsync<ConversationFolderDeleteResult>(route);
                },
                (deleted, remaining) =>
                {
                    if (!json) AnsiConsole.MarkupLine("[dim]Deleted " + deleted + " conversations, " + remaining + " left.[/]");
                }).ConfigureAwait(false);
            if (json)
            {
                WriteResponseJson(result);
                return result.Complete ? 0 : 1;
            }

            if (!result.Complete)
            {
                HelmConsole.Error.MarkupLine("[red]Not everything went:[/] " + result.RemainingConversations + " conversations could not be deleted, so the folder is still there. " + result.DeletedConversations + " were deleted.");
                foreach (string reason in result.Skipped.Take(10).Select(s => s.Id + ": " + s.Reason)) HelmConsole.Error.MarkupLine("  " + Markup.Escape(reason));
                return 1;
            }

            AnsiConsole.MarkupLine("[green]Folder deleted:[/] [bold]" + Markup.Escape(path) + "[/]. " + (settings.KeepConversations ? "What was in it is one level up." : "Conversations deleted: " + result.DeletedConversations + ", folders deleted: " + result.DeletedFolders + "."));
            return 0;
        }

        private static string Effect(ConversationFolder folder, bool keep)
        {
            int conversations = folder.TotalConversations + folder.TotalArchived;
            if (conversations + folder.TotalFolders == 0) return "It is empty.";
            string counts = conversations + " conversations and " + folder.TotalFolders + " subfolders in it";
            if (keep) return "The " + counts + " move up one level. No conversation is deleted.";
            return "This deletes " + counts + "."
                + (folder.TotalArchived > 0 ? " " + folder.TotalArchived + " of the conversations are archived." : "")
                + (folder.TotalPinned > 0 ? " " + folder.TotalPinned + " of the conversations are pinned." : "")
                + " There is no undo. --keep-conversations moves everything in the folder up one level instead.";
        }
    }
}
