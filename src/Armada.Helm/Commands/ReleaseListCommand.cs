namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List releases
    /// </summary>
    [Description("List releases")]
    public class ReleaseListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Release> releases = await GetAllAsync<Release>("/api/v1/releases").ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(releases.Objects);
                return 0;
            }

            if (releases.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]No releases.[/] Start one with [green]armada release start <vessel> --dry-run[/].");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Releases (" + releases.Objects.Count + ")", null);
            table.AddColumn(ListNotes.NamedColumn("Release", releases.Objects.Select(r => r.Id)));
            foreach (string column in new[] { "Version", "Status", "Created" }) table.AddColumn(column);
            foreach (Release release in releases.Objects)
                table.AddRow(ListNotes.Named(release.Title, release.Id), Markup.Escape(release.Version ?? "-"), Markup.Escape(OrganizationWords.Say(release.Status)), ListNotes.When(release.CreatedUtc));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
