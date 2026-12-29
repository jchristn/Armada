namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Tui.Ask.Folders;

    /// <summary>
    /// Rename, move, open or close a conversation folder.
    /// </summary>
    [Description("Rename, move, open or close a folder")]
    public class ExecutiveFolderUpdateCommand : ExecutiveCommandBase<ExecutiveFolderUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveFolderUpdateSettings settings, CancellationToken cancellationToken)
        {
            bool parent = !String.IsNullOrWhiteSpace(settings.Parent);
            bool before = !String.IsNullOrWhiteSpace(settings.Before);
            if (parent && settings.Top) throw new ArgumentException("Give --parent or --top, not both.");
            if (before && settings.Last) throw new ArgumentException("Give --before or --last, not both.");
            if (settings.Collapse && settings.Expand) throw new ArgumentException("Give --collapse or --expand, not both.");
            if (settings.NewName == null && !parent && !settings.Top && !before && !settings.Last && !settings.Collapse && !settings.Expand)
                throw new ArgumentException("Nothing to change. Give --name, --parent, --top, --before, --last, --collapse or --expand.");

            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            List<ConversationFolder> folders = await ReadFoldersAsync(executive).ConfigureAwait(false);
            ConversationFolder folder = ConversationFolderFinder.Find(folders, settings.Folder, executive);
            ConversationFolderUpdateRequest request = new ConversationFolderUpdateRequest { Name = settings.NewName };
            if (settings.Collapse || settings.Expand) request.Collapsed = settings.Collapse;
            if (settings.Top) request.ParentFolderId = "";
            if (parent) request.ParentFolderId = ConversationFolderFinder.Find(folders, settings.Parent!, executive).Id;
            if (settings.Last) request.BeforeFolderId = "";
            if (before)
            {
                ConversationFolder next = ConversationFolderFinder.Find(folders, settings.Before!, executive);
                request.BeforeFolderId = next.Id;
                if (request.ParentFolderId == null && next.ParentFolderId != folder.ParentFolderId) request.ParentFolderId = next.ParentFolderId ?? "";
            }

            ConversationFolder? updated = await PutAsync<ConversationFolder>(PathOfFolder(folder), request).ConfigureAwait(false);
            if (updated == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(updated);
                return 0;
            }

            string above = ConversationFolderLogic.FolderPath(folders, updated.ParentFolderId);
            AnsiConsole.MarkupLine("[green]Folder saved:[/] [bold]" + Markup.Escape((above.Length > 0 ? above + " / " : "") + updated.Name) + "[/] " + Markup.Escape(updated.Id));
            return 0;
        }
    }
}
