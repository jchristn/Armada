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
                AnsiConsole.MarkupLine("[dim]No scratch workspaces.[/] A mission gets one with [green]armada go \"...\" --workspace scratch[/].");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Scratch workspaces (" + workspaces.Count + ")", null);
            foreach (string column in new[] { "Id", "Kind", "Status", "Used", "Limit", "Mission", "Host", "Expires" }) table.AddColumn(column);
            foreach (ScratchWorkspace workspace in workspaces)
                table.AddRow(Markup.Escape(workspace.Id), workspace.Kind.ToString(), workspace.Status.ToString(), BlackBoxCli.Bytes(workspace.BytesUsed), BlackBoxCli.Bytes(workspace.MaxBytes),
                    Markup.Escape(workspace.MissionId ?? "-"), Markup.Escape(workspace.HarborId ?? "Admiral"), workspace.ExpiresUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "-");
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
