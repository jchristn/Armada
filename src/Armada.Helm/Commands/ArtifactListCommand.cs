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
    /// List artifacts: files missions, turns and people stored that are not commits.
    /// </summary>
    [Description("List artifacts")]
    public class ArtifactListCommand : BaseCommand<ArtifactListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ArtifactListSettings settings, CancellationToken cancellationToken)
        {
            string path = "/api/v1/artifacts/enumerate" + (String.IsNullOrWhiteSpace(settings.Mission) ? "" : "?missionId=" + Uri.EscapeDataString(settings.Mission.Trim()));
            List<Artifact> artifacts = await EnumerateAllAsync<Artifact>(path).ConfigureAwait(false) ?? new List<Artifact>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(artifacts);
                return 0;
            }

            if (artifacts.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]No artifacts.[/] Store a file with [green]armada artifact put <file>[/].");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Artifacts (" + artifacts.Count + ")", null);
            foreach (string column in new[] { "Id", "Name", "Type", "Size", "Mission", "Stored" }) table.AddColumn(column);
            foreach (Artifact artifact in artifacts)
                table.AddRow(Markup.Escape(artifact.Id), Markup.Escape(artifact.Name), Markup.Escape(artifact.MediaType), BlackBoxCli.Bytes(artifact.SizeBytes), Markup.Escape(artifact.MissionId ?? "-"), artifact.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
