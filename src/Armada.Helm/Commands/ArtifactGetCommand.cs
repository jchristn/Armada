namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Download an artifact to a file or to standard output.
    /// </summary>
    [Description("Download an artifact")]
    public class ArtifactGetCommand : BaseCommand<ArtifactGetSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ArtifactGetSettings settings, CancellationToken cancellationToken)
        {
            string id = Uri.EscapeDataString(settings.Id.Trim());
            Artifact? artifact = await GetAsync<Artifact>("/api/v1/artifacts/" + id).ConfigureAwait(false);
            if (artifact == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(artifact);
                return 0;
            }

            byte[] content = await DownloadAsync("/api/v1/artifacts/" + id + "/content", cancellationToken).ConfigureAwait(false);
            if (settings.Output == "-")
            {
                using (Stream output = Console.OpenStandardOutput()) await output.WriteAsync(content, cancellationToken).ConfigureAwait(false);
                return 0;
            }

            // The name comes from whoever stored it, so only its last part is used, and an existing file is kept.
            string target = !String.IsNullOrWhiteSpace(settings.Output) ? settings.Output : Path.GetFileName(artifact.Name.Replace('\\', '/'));
            if (String.IsNullOrWhiteSpace(target) || target == "." || target == "..") target = artifact.Id;
            if (File.Exists(target) && !settings.Force)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(target) + " exists.[/] Use --output or --force.");
                return 1;
            }

            await File.WriteAllBytesAsync(target, content, cancellationToken).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[green]Saved[/] " + Markup.Escape(target) + " (" + BlackBoxCli.Bytes(content.Length) + ")");
            return 0;
        }
    }
}
