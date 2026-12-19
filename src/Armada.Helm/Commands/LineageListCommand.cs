namespace Armada.Helm.Commands
{
    using System.Linq;
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Activity;

    /// <summary>
    /// List lineages.
    /// </summary>
    [Description("List lineages: what each piece of work caused")]
    public class LineageListCommand : BaseCommand<LineageListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, LineageListSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Lineage>? page = await PostAsync<EnumerationResult<Lineage>>(AppendPagination("/api/v1/lineages/enumerate", settings), new LineageEnumerateRequest { Status = settings.Status }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No lineages.[/]");
                return 0;
            }

            EntityNames names = await ReadNamesAsync(page.Objects.Select(l => l.RootEmployeeId)).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId(null, "Started by, last work (UTC)", "State", "Missions", "Turns", "ID");
            foreach (Lineage lineage in page.Objects)
                table.AddRow(Markup.Escape(LineageText.Root(lineage.RootKind) + (lineage.RootEmployeeId == null ? "" : ", with " + names.Of(lineage.RootEmployeeId))) + "\n[dim]" + OrganizationWords.Time(lineage.LastActivityUtc) + "[/]", lineage.State == LineageStateEnum.Frozen ? "[gold1]Frozen[/]" : lineage.State.ToString(),
                    lineage.MissionCount.ToString(), lineage.TurnCount.ToString(), Markup.Escape(lineage.Id));
            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }
    }
}
