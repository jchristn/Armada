namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using Armada.Core.Enums;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show a scratch workspace and the files at its root.
    /// </summary>
    [Description("Show a scratch workspace and its files")]
    public class ScratchShowCommand : BaseCommand<ScratchIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ScratchIdSettings settings, CancellationToken cancellationToken)
        {
            string id = Uri.EscapeDataString(settings.Id.Trim());
            ScratchWorkspace? workspace = await GetAsync<ScratchWorkspace>("/api/v1/scratch-workspaces/" + id).ConfigureAwait(false);
            if (workspace == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(workspace);
                return 0;
            }

            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(workspace.Id) + "[/] " + workspace.Kind + ", " + workspace.Status);
            AnsiConsole.MarkupLine("  Host:     " + Markup.Escape(workspace.HarborId ?? "Admiral"));
            AnsiConsole.MarkupLine("  Folder:   " + Markup.Escape(workspace.Path ?? "-"));
            AnsiConsole.MarkupLine("  Used:     " + BlackBoxCli.Bytes(workspace.BytesUsed) + " of " + BlackBoxCli.Bytes(workspace.MaxBytes));
            AnsiConsole.MarkupLine("  Mission:  " + Markup.Escape(workspace.MissionId ?? "-"));
            AnsiConsole.MarkupLine("  Employee: " + Markup.Escape(workspace.EmployeeId ?? "-"));
            AnsiConsole.MarkupLine("  Expires:  " + (workspace.ExpiresUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? (workspace.Kind == ScratchWorkspaceKindEnum.Persistent ? "never" : "when its work closes")));
            if (!String.IsNullOrWhiteSpace(workspace.Note)) AnsiConsole.MarkupLine("  Note:     " + Markup.Escape(workspace.Note));
            if (workspace.Status != ScratchWorkspaceStatusEnum.Ready) return 0;

            WorkspaceTreeResult? tree = await GetAsync<WorkspaceTreeResult>("/api/v1/workspace/scratch/" + id + "/tree?maxResults=100").ConfigureAwait(false);
            foreach (WorkspaceTreeEntry entry in tree?.Entries ?? new List<WorkspaceTreeEntry>())
                AnsiConsole.MarkupLine("    " + Markup.Escape(entry.Name) + (entry.IsDirectory ? "/" : ""));
            if (tree != null && tree.Entries.Count == 0) AnsiConsole.MarkupLine("    [dim]Empty[/]");
            if (tree != null && tree.TotalRecords > tree.Entries.Count) AnsiConsole.MarkupLine("    [dim]and " + (tree.TotalRecords - tree.Entries.Count) + " more[/]");
            return 0;
        }
    }
}
