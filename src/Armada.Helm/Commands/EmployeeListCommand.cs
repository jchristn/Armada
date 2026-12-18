namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List employees with their captain priority and tier-up ladder sizes.
    /// </summary>
    [Description("List employees")]
    public class EmployeeListCommand : BaseCommand<BaseSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BaseSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Employee>? result = await PostAsync<EnumerationResult<Employee>>(
                "/api/v1/employees/enumerate", settings.ApplyPaging(new EmployeeEnumerateRequest(), 100)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            if (result == null || result.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No employees found.[/]");
                return 0;
            }

            TableRenderer.RenderPaginationHeader(result);
            Table table = TableRenderer.CreateTable("Employees", null);
            table.AddColumn("Name");
            table.AddColumn("Duties");
            table.AddColumn("Status");
            table.AddColumn("Built in");
            table.AddColumn("Priorities");
            table.AddColumn("Ladder");
            foreach (Employee employee in result.Objects)
            {
                table.AddRow(
                    Markup.Escape(employee.Name),
                    Markup.Escape(String.Join(", ", employee.Duties)),
                    employee.Status.ToString(),
                    employee.IsBuiltIn ? "yes" : "",
                    employee.CaptainPriorities.Count.ToString(CultureInfo.InvariantCulture),
                    employee.Ladder.Count.ToString(CultureInfo.InvariantCulture));
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]" + EmployeeRendering.DutyExplanation + " 'armada employee show <name>' describes one employee.[/]");
            return 0;
        }
    }
}
