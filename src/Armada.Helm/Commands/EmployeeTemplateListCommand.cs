namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// armada employee-template list.
    /// </summary>
    [Description("List employee templates: the built-in ones, then the tenant's own")]
    public class EmployeeTemplateListCommand : BaseCommand<BaseSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BaseSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<EmployeeTemplate>? page = await PostAsync<EnumerationResult<EmployeeTemplate>>(AppendPagination("/api/v1/employee-templates/enumerate", settings), new EmployeeTemplateEnumerateRequest()).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No templates.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "Name", "Title", "Duties", "Reports to", "Source" }) table.AddColumn(column);
            foreach (EmployeeTemplate template in page.Objects)
                table.AddRow(Markup.Escape(template.Name), Markup.Escape(template.Title), OrganizationWords.Duties(template.Duties), Markup.Escape(template.ReportsTo ?? "-"), template.Source.ToString());
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]Read one with: armada employee-template show <name>. Hire from it with: armada employee hire <name> --template <template>[/]");
            return 0;
        }
    }
}
