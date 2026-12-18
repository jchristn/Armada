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

    /// <summary>
    /// armada employee hire: hire an employee from a template or a definition, or preview the hire with --dry-run.
    /// </summary>
    [Description("Hire an employee from a template or a definition; --dry-run prints the preview")]
    public class EmployeeHireCommand : BaseCommand<EmployeeHireSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeHireSettings settings, CancellationToken cancellationToken)
        {
            HireRequest request = new HireRequest
            {
                Name = settings.Name,
                Title = settings.Title,
                TemplateId = settings.Template,
                ParentEmployeeId = settings.Manager,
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

                if (preview != null) WritePreview(preview);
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

        private static void WritePreview(HirePreview preview)
        {
            string outcome = preview.Outcome == HireOutcomeEnum.Hired ? "[green]Would hire[/]" : preview.Outcome == HireOutcomeEnum.Requested ? "[gold1]Would ask a person (hire request)[/]" : "[red]Would be refused[/]";
            AnsiConsole.MarkupLine(outcome + " " + Markup.Escape(preview.Employee.Name) + (preview.Employee.Title == null ? "" : " as " + Markup.Escape(preview.Employee.Title))
                + ", duties " + Markup.Escape(String.Join(", ", preview.Employee.Duties)) + ", origin " + preview.Origin + ".");
            if (!String.IsNullOrEmpty(preview.Message)) AnsiConsole.MarkupLine(Markup.Escape(preview.Message));
            if (preview.Authority.Count > 0)
            {
                Table authority = new Table();
                foreach (string column in new[] { "Asked", "Given", "Why" }) authority.AddColumn(column);
                foreach (HireAuthorityLine line in preview.Authority)
                    authority.AddRow(Markup.Escape(line.Asked.Kind?.ToString() ?? "-"), line.Granted == null ? "nothing" : Markup.Escape(String.Join(", ", line.Granted.Scopes.Select(s => s.Kind + " " + s.Value))) + (line.Cut ? " (cut)" : ""), Markup.Escape(line.Why ?? ""));
                AnsiConsole.Write(authority);
            }

            if (preview.Guards.Count > 0)
            {
                Table guards = new Table();
                foreach (string column in new[] { "Guard", "With the hire", "Limit", "Passes" }) guards.AddColumn(column);
                foreach (HireGuardLine line in preview.Guards) guards.AddRow(line.Guard.ToString(), line.Used.ToString(), line.Enabled ? line.Limit.ToString() : "off", line.Passes ? "yes" : "[red]no[/]");
                AnsiConsole.Write(guards);
            }
        }
    }
}
