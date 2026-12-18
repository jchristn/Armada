namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// armada employee-template import: add a template from a role file or from the library.
    /// </summary>
    [Description("Add an employee template from a role file, or from the library by name")]
    public class EmployeeTemplateImportCommand : BaseCommand<EmployeeTemplateImportSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeTemplateImportSettings settings, CancellationToken cancellationToken)
        {
            EmployeeTemplateImportRequest request = new EmployeeTemplateImportRequest { Name = settings.Name };
            if (File.Exists(settings.Source)) request.Markdown = await File.ReadAllTextAsync(settings.Source, cancellationToken).ConfigureAwait(false);
            else request.LibraryName = settings.Source;
            EmployeeTemplate? template = await PostAsync<EmployeeTemplate>("/api/v1/employee-templates/import", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(template);
                return 0;
            }

            if (template == null) return 1;
            AnsiConsole.MarkupLine("[green]Added " + Markup.Escape(template.Title) + " as " + Markup.Escape(template.Name) + " (" + Markup.Escape(template.Id) + ").[/]");
            return 0;
        }
    }
}
