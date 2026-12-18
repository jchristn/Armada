namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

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

            Table table = new Table();
            foreach (string column in new[] { "ID", "Started by", "State", "Missions", "Turns", "Last work (UTC)" }) table.AddColumn(column);
            foreach (Lineage lineage in page.Objects)
                table.AddRow(Markup.Escape(lineage.Id), lineage.RootKind + (lineage.RootReference == null ? "" : " " + Markup.Escape(lineage.RootReference)), lineage.State.ToString(),
                    lineage.MissionCount.ToString(), lineage.TurnCount.ToString(), lineage.LastActivityUtc.ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
