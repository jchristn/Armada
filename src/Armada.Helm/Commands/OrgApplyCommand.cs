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
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Apply an organization manifest, or with --dry-run print what it would do.
    /// </summary>
    [Description("Apply an organization manifest")]
    public class OrgApplyCommand : BaseCommand<OrgApplySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgApplySettings settings, CancellationToken cancellationToken)
        {
            string text = settings.File == "-" ? await Console.In.ReadToEndAsync(cancellationToken).ConfigureAwait(false) : await File.ReadAllTextAsync(settings.File, cancellationToken).ConfigureAwait(false);
            ManifestApplyRequest request = new ManifestApplyRequest
            {
                Manifest = text,
                Reason = settings.Reason,
                GrantAuthority = settings.GrantAuthority,
                Only = (settings.Only ?? Array.Empty<string>()).ToList()
            };
            bool json = IsJsonMode(settings);
            if (settings.DryRun)
            {
                ManifestPlan? plan = await PostAsync<ManifestPlan>("/api/v1/organization/manifest/apply/preview", request).ConfigureAwait(false);
                if (plan == null) return 1;
                if (json)
                {
                    WriteJson(plan);
                    return plan.Valid ? 0 : 1;
                }

                if (!plan.Valid)
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(settings.File) + " does not validate:[/]");
                    foreach (ManifestValidationError error in plan.Errors)
                        HelmConsole.Error.MarkupLine("  " + Markup.Escape((error.Line > 0 ? "line " + error.Line + ": " : "") + error.Message));
                    return 1;
                }

                AnsiConsole.MarkupLine("Applying " + Markup.Escape(settings.File) + " would do the following. Nothing was changed.");
                WriteSteps(plan.Steps);
                WriteChecklist(plan.Checklist);
                return 0;
            }

            ManifestApply? apply = await PostAsync<ManifestApply>("/api/v1/organization/manifest/apply", request).ConfigureAwait(false);
            if (apply == null) return 1;
            if (json)
            {
                WriteJson(apply);
                return 0;
            }

            AnsiConsole.MarkupLine((apply.Status == ManifestApplyStatusEnum.Applied ? "[green]Applied[/] " : "[gold1]Partly applied[/] ") + Markup.Escape(settings.File) + " [dim](" + Markup.Escape(apply.Id) + ")[/].");
            WriteSteps(apply.Steps);
            WriteChecklist(apply.Checklist);
            if (apply.Steps.Count > 0) AnsiConsole.MarkupLine("Undo it with: armada org revert " + Markup.Escape(apply.Id));
            return 0;
        }

        private static void WriteSteps(List<ManifestStep> steps)
        {
            if (steps.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]Nothing to change: the organization already matches the manifest.[/]");
                return;
            }

            foreach (ManifestStep step in steps)
            {
                string outcome = step.Outcome switch
                {
                    ManifestStepOutcomeEnum.Planned => "",
                    ManifestStepOutcomeEnum.Applied => " [green]applied[/]",
                    ManifestStepOutcomeEnum.Requested => " [gold1]asked for[/]",
                    _ => " [red]" + step.Outcome.ToString().ToLowerInvariant() + "[/]"
                };
                AnsiConsole.MarkupLine(step.Order + ". [bold]" + Verb(step.Kind) + "[/] " + Markup.Escape(step.EmployeeName) + (step.Line > 0 ? " [dim](line " + step.Line + ")[/]" : "") + outcome);
                foreach (ManifestFieldChange change in step.Changes)
                    AnsiConsole.MarkupLine("     " + Markup.Escape(change.Field) + ": " + (change.Before == null ? "" : Markup.Escape(OneLine(change.Before)) + " -> ") + Markup.Escape(OneLine(change.After ?? "(none)")));
                if (!String.IsNullOrEmpty(step.Message)) AnsiConsole.MarkupLine("     [dim]" + Markup.Escape(step.Message) + "[/]");
            }
        }

        private static void WriteChecklist(List<ManifestChecklistItem> checklist)
        {
            if (checklist.Count == 0) return;
            AnsiConsole.MarkupLine("");
            AnsiConsole.MarkupLine("[bold]Still to do, in this order:[/]");
            foreach (ManifestChecklistItem item in checklist)
            {
                AnsiConsole.MarkupLine(item.Order + ". " + Markup.Escape(item.Text) + (item.Employees.Count > 0 ? " [dim](" + Markup.Escape(String.Join(", ", item.Employees)) + ")[/]" : ""));
                if (!String.IsNullOrEmpty(item.Command)) AnsiConsole.MarkupLine("     " + Markup.Escape(item.Command));
            }
        }

        private static string Verb(ManifestStepKindEnum kind)
        {
            return kind switch
            {
                ManifestStepKindEnum.Create => "hire",
                ManifestStepKindEnum.Change => "change",
                ManifestStepKindEnum.Move => "move",
                ManifestStepKindEnum.Retire => "retire",
                ManifestStepKindEnum.GrantAuthority => "grant",
                ManifestStepKindEnum.CreateTemplate => "create template for",
                _ => "change template of"
            };
        }

        private static string OneLine(string text)
        {
            string line = text.Replace("\r", "", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
            return line.Length <= 100 ? line : line.Substring(0, 100) + "...";
        }
    }
}
