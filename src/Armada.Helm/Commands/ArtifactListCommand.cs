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
            table.AddColumn(ListNotes.NamedColumn("Name", artifacts.Select(a => a.Id)));
            foreach (string column in new[] { "Type", "Size", "From", "Stored" }) table.AddColumn(column);
            foreach (Artifact artifact in artifacts)
                table.AddRow(ListNotes.Named(artifact.Name, artifact.Id), Markup.Escape(artifact.MediaType), BlackBoxCli.Bytes(artifact.SizeBytes), artifact.Origin.ToString(), ListNotes.When(artifact.CreatedUtc));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
