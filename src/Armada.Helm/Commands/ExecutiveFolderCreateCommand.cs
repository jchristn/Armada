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
    /// Make a conversation folder.
    /// </summary>
    [Description("Make a folder for your conversations with an executive")]
    public class ExecutiveFolderCreateCommand : ExecutiveCommandBase<ExecutiveFolderCreateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveFolderCreateSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            string? parentId = null;
            string path = settings.FolderName.Trim();
            if (!String.IsNullOrWhiteSpace(settings.Parent))
            {
                List<ConversationFolder> folders = await ReadFoldersAsync(executive).ConfigureAwait(false);
                parentId = ConversationFolderFinder.Find(folders, settings.Parent, executive).Id;
                path = ConversationFolderLogic.FolderPath(folders, parentId) + " / " + path;
            }

            ConversationFolder? folder = await PostAsync<ConversationFolder>("/api/v1/conversation-folders", new ConversationFolderCreateRequest { EmployeeId = executive.Id, Name = settings.FolderName, ParentFolderId = parentId }).ConfigureAwait(false);
            if (folder == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(folder);
            else AnsiConsole.MarkupLine("[green]Folder created:[/] [bold]" + Markup.Escape(path) + "[/] " + Markup.Escape(folder.Id));
            return 0;
        }
    }
}
