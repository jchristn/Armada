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
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List executives.
    /// </summary>
    [Description("List the executives you may talk to")]
    public class ExecutiveListCommand : BaseCommand<ExecutiveListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveListSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Employee>? page = await PostAsync<EnumerationResult<Employee>>(AppendPagination("/api/v1/executives/enumerate", settings), new EmployeeEnumerateRequest { ExcludeRetired = !settings.All }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No executives.[/] Create one with: armada executive create <name>");
                return 0;
            }

            EntityNames names = await ReadNamesAsync(page.Objects.Select(e => e.OwnerUserId)).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId("Executives (" + page.TotalRecords + ")", "Name", "Title", "Status", "Answers to", "ID");
            foreach (Employee executive in page.Objects)
                table.AddRow(Markup.Escape(executive.Name), Markup.Escape(executive.Title ?? "-"), executive.Status.ToString(), Markup.Escape(names.Of(executive.OwnerUserId) ?? "everyone"), Markup.Escape(executive.Id));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
