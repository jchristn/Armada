namespace Armada.Helm.Commands
{
    using System.Linq;
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List trials and shadow runs.
    /// </summary>
    [Description("List trials and shadow runs")]
    public class TrialListCommand : EmployeeCommandBase<TrialListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TrialListSettings settings, CancellationToken cancellationToken)
        {
            string? employeeId = null;
            if (!String.IsNullOrWhiteSpace(settings.Employee))
            {
                Employee? employee = await ReadEmployeeAsync(settings.Employee).ConfigureAwait(false);
                if (employee == null) return 1;
                employeeId = employee.Id;
            }

            TrialEnumerateRequest query = settings.ApplyPaging(new TrialEnumerateRequest { EmployeeId = employeeId, Status = settings.All ? null : "Running" }, 100);
            EnumerationResult<RetuneTrial>? page = await PostAsync<EnumerationResult<RetuneTrial>>("/api/v1/trials/enumerate", query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine(settings.All ? "[gold1]No trials.[/]" : "[gold1]No trial is running.[/]");
                return 0;
            }

            EntityNames names = await ReadNamesAsync(page.Objects.Select(t => t.EmployeeId)).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId(null, "Employee", "State", "New", "In use", "ID");
            foreach (RetuneTrial trial in page.Objects)
                table.AddRow(Markup.Escape(names.Of(trial.EmployeeId) ?? "-") + "\n[dim]" + (trial.Kind == RetuneTrialKindEnum.Shadow ? "Shadow, rev. " : "Trial, rev. ") + trial.RevisionNumber + "[/]",
                    (trial.Outcome?.ToString() ?? trial.State.ToString()) + "\n[dim]" + trial.CreatedUtc.ToString("yyyy-MM-dd") + "[/]", trial.CandidatePassed + "/" + trial.CandidateRuns, trial.BaselinePassed + "/" + trial.BaselineRuns, Markup.Escape(trial.Id));
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]New and In use: missions passed out of missions run, with the new revision and with the one in use.[/]");
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }
    }
}
