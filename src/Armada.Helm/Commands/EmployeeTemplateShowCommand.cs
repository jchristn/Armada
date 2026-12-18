namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// armada employee-template show.
    /// </summary>
    [Description("Show an employee template with its instructions")]
    public class EmployeeTemplateShowCommand : BaseCommand<EmployeeTemplateNameSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeTemplateNameSettings settings, CancellationToken cancellationToken)
        {
            EmployeeTemplate? template = await GetAsync<EmployeeTemplate>("/api/v1/employee-templates/" + Uri.EscapeDataString(settings.Name)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(template);
                return 0;
            }

            if (template == null)
            {
                HelmConsole.Error.MarkupLine("[red]Template not found.[/]");
                return 1;
            }

            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(template.Title) + "[/] (" + Markup.Escape(template.Name) + ", " + template.Source + ")");
            AnsiConsole.MarkupLine("Duties: " + Markup.Escape(String.Join(", ", template.Duties)) + (template.PlannedDuties.Count == 0 ? "" : "; still to come: " + Markup.Escape(String.Join(", ", template.PlannedDuties))));
            if (template.ReportsTo != null) AnsiConsole.MarkupLine("Reports to: " + Markup.Escape(template.ReportsTo));
            if (template.Description != null) AnsiConsole.MarkupLine(Markup.Escape(template.Description));
            if (template.Instructions != null)
            {
                AnsiConsole.WriteLine();
                AnsiConsole.WriteLine(template.Instructions);
            }

            return 0;
        }
    }
}
