namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Organization;

    /// <summary>
    /// armada employee hire: hire an employee from a template or a definition, or preview the hire with --dry-run.
    /// </summary>
    [Description("Hire an employee from a template or a definition; --dry-run prints the preview")]
    public class EmployeeHireCommand : EmployeeCommandBase<EmployeeHireSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeHireSettings settings, CancellationToken cancellationToken)
        {
            string? managerId = null;
            if (!String.IsNullOrWhiteSpace(settings.Manager))
            {
                Employee? manager = await ReadEmployeeAsync(settings.Manager).ConfigureAwait(false);
                if (manager == null) return 1;
                managerId = manager.Id;
            }

            HireRequest request = new HireRequest
            {
                Name = settings.Name,
                Title = settings.Title,
                TemplateId = settings.Template,
                ParentEmployeeId = managerId,
                DefaultCaptainId = settings.Captain,
                Reason = settings.Reason
            };
            if (settings.Duties != null && settings.Duties.Length > 0)
            {
                request.Duties = new List<DutyEnum>();
                foreach (string duty in settings.Duties)
                {
                    if (!EnumNames.TryParse(duty, true, out DutyEnum parsed))
                    {
                        HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(duty) + " is not a duty. The duties are " + String.Join(", ", Enum.GetNames<DutyEnum>()) + ".[/]");
                        return 1;
                    }

                    request.Duties.Add(parsed);
                }
            }

            if (!String.IsNullOrWhiteSpace(settings.InstructionsFile))
            {
                if (!File.Exists(settings.InstructionsFile))
                {
                    HelmConsole.Error.MarkupLine("[red]No file at " + Markup.Escape(settings.InstructionsFile) + ".[/]");
                    return 1;
                }

                request.Instructions = await File.ReadAllTextAsync(settings.InstructionsFile, cancellationToken).ConfigureAwait(false);
            }

            if (settings.DryRun)
            {
                HirePreview? preview = await PostAsync<HirePreview>("/api/v1/employees/hire/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteJson(preview);
                    return 0;
                }

                if (preview != null) await WritePreviewAsync(preview).ConfigureAwait(false);
                return 0;
            }

            HireResult? result = await PostAsync<HireResult>("/api/v1/employees/hire", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            if (result == null) return 1;
            AnsiConsole.MarkupLine((result.Outcome == HireOutcomeEnum.Hired ? "[green]" : "[gold1]") + Markup.Escape(result.Message) + "[/]");
            return 0;
        }

        private async Task WritePreviewAsync(HirePreview preview)
        {
            EntityNames names = await ReadNamesAsync(new[] { preview.Employee.ParentEmployeeId }).ConfigureAwait(false);
            AnsiConsole.WriteLine(TreeOperationText.Hire(OrganizationWords.English, preview, names.Of(preview.Employee.ParentEmployeeId)));
            foreach (HireGuardLine line in preview.Guards.Where(g => g.Enabled && !g.Passes))
                AnsiConsole.MarkupLine("  [red]Over a limit[/]: " + Markup.Escape(OrganizationWords.Say(line.Guard)) + ", " + line.Used + " with this hire, " + line.Limit + " allowed");
            AnsiConsole.MarkupLine("[dim]This is a preview. Nobody was hired.[/]");
        }

    }
}
