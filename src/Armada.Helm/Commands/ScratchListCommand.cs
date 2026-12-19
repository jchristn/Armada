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
    using Armada.Helm.Rendering;

    /// <summary>
    /// List scratch workspaces: the directories of missions without a repository.
    /// </summary>
    [Description("List scratch workspaces")]
    public class ScratchListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<ScratchWorkspace> workspaces = await EnumerateAllAsync<ScratchWorkspace>("/api/v1/scratch-workspaces/enumerate").ConfigureAwait(false) ?? new List<ScratchWorkspace>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(workspaces);
                return 0;
            }

            if (workspaces.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]No scratch workspaces.[/] " + MemberHints.Start(await ReadMemberAsync().ConfigureAwait(false), "A mission gets one with [green]armada go \"...\" --workspace scratch[/]."));
                return 0;
            }

            Table table = TableRenderer.CreateTable("Scratch workspaces (" + workspaces.Count + ")", null);
            table.AddColumn(ListNotes.NamedColumn("Kind", workspaces.Select(w => w.Id)));
            table.AddColumn(new TableColumn("Mission").NoWrap());
            foreach (string column in new[] { "Status", "Used" }) table.AddColumn(column);
            foreach (ScratchWorkspace workspace in workspaces)
                table.AddRow(ListNotes.Named(workspace.Kind.ToString(), workspace.Id), Markup.Escape(workspace.MissionId ?? "-"), workspace.Status.ToString(), BlackBoxCli.Bytes(workspace.BytesUsed));
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]armada scratch show <id> says where one is, its limit and when it is cleaned up.[/]");
            return 0;
        }
    }
}
