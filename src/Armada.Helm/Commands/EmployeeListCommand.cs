namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.Linq;
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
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
            foreach (string column in new[] { "Name", "Duties", "Status", "Manager", "Built in" }) table.AddColumn(column);
            Dictionary<string, string> managers = result.Objects.ToDictionary(e => e.Id, e => e.Name, StringComparer.Ordinal);
            EntityNames names = result.Objects.Any(e => e.ParentEmployeeId != null && !managers.ContainsKey(e.ParentEmployeeId))
                ? await ReadNamesAsync(result.Objects.Select(e => e.ParentEmployeeId)).ConfigureAwait(false) : new EntityNames();
            foreach (KeyValuePair<string, string> manager in managers) names.ById[manager.Key] = manager.Value;
            foreach (Employee employee in result.Objects)
            {
                table.AddRow(
                    Markup.Escape(employee.Name) + (String.IsNullOrEmpty(employee.Title) ? "" : "\n[dim]" + Markup.Escape(employee.Title) + "[/]"),
                    OrganizationWords.Duties(employee.Duties),
                    employee.Status == EmployeeStatusEnum.Active ? "Active" : "[gold1]" + employee.Status + "[/]",
                    Markup.Escape(names.Of(employee.ParentEmployeeId) ?? "-"),
                    employee.IsBuiltIn ? "yes" : "");
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]" + EmployeeRendering.DutyExplanation + " 'armada employee show <name>' describes one employee.[/]");
            return 0;
        }
    }
}
