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
    /// armada employee-template library: the roles that ship with Armada.
    /// </summary>
    [Description("List the role templates that ship with Armada, in the order a company is hired in")]
    public class EmployeeTemplateLibraryCommand : BaseCommand<BaseSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BaseSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<EmployeeTemplateLibraryEntry>? page = await PostAsync<EnumerationResult<EmployeeTemplateLibraryEntry>>(AppendPagination("/api/v1/employee-templates/library/enumerate", settings), new PagedQuery { MaxResults = settings.MaxResults ?? 100 }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]The library is empty.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "#", "Name", "Title", "Category", "Duties", "Reports to", "Added" }) table.AddColumn(column);
            foreach (EmployeeTemplateLibraryEntry entry in page.Objects)
                table.AddRow(entry.Order.ToString(), Markup.Escape(entry.Name), Markup.Escape(entry.Title), Markup.Escape(entry.Category ?? "-"),
                    Markup.Escape(String.Join(", ", entry.Duties) + (entry.PlannedDuties.Count == 0 ? "" : " (+" + String.Join(", ", entry.PlannedDuties) + ")")), Markup.Escape(entry.ReportsTo ?? "-"), entry.Added ? "yes" : "");
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
