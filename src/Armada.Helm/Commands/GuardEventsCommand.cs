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
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// List the trips of the guards.
    /// </summary>
    [Description("List guard trips, newest first")]
    public class GuardEventsCommand : BaseCommand<GuardEventsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, GuardEventsSettings settings, CancellationToken cancellationToken)
        {
            GuardEventEnumerateRequest query = new GuardEventEnumerateRequest { EmployeeId = settings.Employee, LineageId = settings.Lineage };
            string path = AppendPagination("/api/v1/guards/events/enumerate" + GuardText.Query(new KeyValuePair<string, string?>("guard", settings.Guard)), settings);
            EnumerationResult<GuardEvent>? page = await PostAsync<EnumerationResult<GuardEvent>>(path, query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return page == null ? 1 : 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[green]No guard has tripped.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "When (UTC)", "Guard", "Used / limit", "Lineage", "What happened" }) table.AddColumn(column);
            foreach (GuardEvent trip in page.Objects)
                table.AddRow(trip.CreatedUtc.ToString("yyyy-MM-dd HH:mm"), trip.Guard.ToString(), trip.Used + " / " + trip.Limit, Markup.Escape(trip.LineageId ?? "-"), Markup.Escape(trip.Detail) + (trip.FreezeId == null ? "" : " [dim]" + Markup.Escape(trip.FreezeId) + "[/]"));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
