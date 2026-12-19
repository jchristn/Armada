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
    /// Store a file as an artifact.
    /// </summary>
    [Description("Store a file as an artifact")]
    public class ArtifactPutCommand : BaseCommand<ArtifactPutSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ArtifactPutSettings settings, CancellationToken cancellationToken)
        {
            byte[] content;
            if (settings.File == "-")
            {
                using (Stream input = Console.OpenStandardInput())
                using (MemoryStream buffer = new MemoryStream())
                {
                    await input.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
                    content = buffer.ToArray();
                }
            }
            else if (!File.Exists(settings.File))
            {
                HelmConsole.Error.MarkupLine("[red]File not found:[/] " + Markup.Escape(settings.File));
                return 1;
            }
            else
            {
                content = await File.ReadAllBytesAsync(settings.File, cancellationToken).ConfigureAwait(false);
            }

            string name = !String.IsNullOrWhiteSpace(settings.Name) ? settings.Name : settings.File == "-" ? "" : Path.GetFileName(settings.File);
            if (name.Length == 0)
            {
                HelmConsole.Error.MarkupLine("[red]Give --name when the content comes from standard input.[/]");
                return 1;
            }

            Artifact? artifact = await PostAsync<Artifact>("/api/v1/artifacts", new ArtifactPutRequest
            {
                Name = name,
                MediaType = settings.MediaType,
                Text = content.Length == 0 ? "" : null,
                ContentBase64 = content.Length == 0 ? null : Convert.ToBase64String(content),
                MissionId = settings.Mission,
                RetentionDays = settings.RetentionDays
            }).ConfigureAwait(false);
            if (artifact == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(artifact);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Stored[/] " + Markup.Escape(artifact.Name) + " as " + Markup.Escape(artifact.Id) + " (" + BlackBoxCli.Bytes(artifact.SizeBytes) + ")");
            return 0;
        }
    }
}
