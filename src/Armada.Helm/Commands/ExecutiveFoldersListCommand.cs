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
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the conversation folders of an executive as a tree.
    /// </summary>
    [Description("List your conversation folders of an executive")]
    public class ExecutiveFoldersListCommand : ExecutiveCommandBase<EmployeeNameSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeNameSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            List<ConversationFolder> folders = await ReadFoldersAsync(executive).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(new EnumerationResult<ConversationFolder> { Objects = folders, TotalRecords = folders.Count });
                return 0;
            }

            if (folders.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No folders for " + Markup.Escape(executive.Name) + ".[/] Make one with: armada executive folders create " + Markup.Escape(executive.Id) + " \"<name>\"");
                return 0;
            }

            // The totals are those of the folder with everything below it, as the other clients show them.
            Table table = TableRenderer.CreateTable("Folders of " + executive.Name + " (" + folders.Count + ")", null);
            foreach (string column in new[] { "Folder", "Conversations", "Unread", "ID" }) table.AddColumn(column);
            table.Columns[3].NoWrap();
            foreach (ConversationFolder folder in folders)
                table.AddRow(new Padder(new Text(folder.Name)).Padding((folder.Depth - 1) * 2, 0, 0, 0), new Text(folder.TotalConversations.ToString()), new Text(folder.TotalUnread > 0 ? folder.TotalUnread.ToString() : "-"), new Text(folder.Id));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
