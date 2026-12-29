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
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the conversations with an executive.
    /// </summary>
    [Description("List your conversations with an executive")]
    public class ExecutiveConversationsCommand : ExecutiveCommandBase<ExecutiveConversationsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveConversationsSettings settings, CancellationToken cancellationToken)
        {
            bool inFolder = !String.IsNullOrWhiteSpace(settings.Folder);
            if (inFolder && settings.Unfiled) throw new ArgumentException("Give --folder or --unfiled, not both.");
            if (settings.Shared && (inFolder || settings.Unfiled)) throw new ArgumentException("--shared lists conversations of others, which are in no folder of yours. Leave out --folder and --unfiled.");
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            ConversationFolder? folder = inFolder ? ConversationFolderFinder.Find(await ReadFoldersAsync(executive).ConfigureAwait(false), settings.Folder!, executive) : null;
            ConversationEnumerateRequest query = new ConversationEnumerateRequest
            {
                EmployeeId = executive.Id,
                Search = settings.Search,
                IncludeArchived = settings.Archived,
                SharedWithMe = settings.Shared,
                FolderId = folder?.Id,
                Unfiled = settings.Unfiled,
                MaxResults = settings.MaxResults,
                Skip = settings.Skip,
                ContinuationToken = settings.ContinuationToken
            };
            EnumerationResult<Conversation>? page = await PostAsync<EnumerationResult<Conversation>>("/api/v1/conversations/enumerate", query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (settings.Shared && (page == null || page.Objects.Count == 0))
            {
                AnsiConsole.MarkupLine("[gold1]Nobody shares a conversation with " + Markup.Escape(executive.Name) + " with you.[/]");
                return 0;
            }

            if (folder != null && (page == null || page.Objects.Count == 0))
            {
                AnsiConsole.MarkupLine("[gold1]No conversations directly in " + Markup.Escape(folder.Name) + ".[/] Move one there with: armada executive folders move " + Markup.Escape(executive.Id) + " <conversation> --to " + Markup.Escape(folder.Id));
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No conversations with " + Markup.Escape(executive.Name) + ".[/] Start one with: armada executive say " + Markup.Escape(executive.Id) + " \"<message>\"");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Conversations with " + executive.Name + (folder != null ? " in " + folder.Name : "") + " (" + page.TotalRecords + ")", null);
            foreach (string column in new[] { "Title", settings.Shared ? "Shared by" : "Shared", "Last message (UTC)", "ID" }) table.AddColumn(column);
            foreach (Conversation conversation in page.Objects)
                table.AddRow(Markup.Escape(conversation.Title), settings.Shared ? Markup.Escape(conversation.UserName ?? conversation.UserId ?? "-") : conversation.Shared ? "yes" : "no", conversation.LastMessageUtc?.ToString("yyyy-MM-dd HH:mm") ?? "-", Markup.Escape(conversation.Id));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
