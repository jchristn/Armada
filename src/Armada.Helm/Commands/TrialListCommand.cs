namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// List trials and shadow runs.
    /// </summary>
    [Description("List trials and shadow runs")]
    public class TrialListCommand : BaseCommand<TrialListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TrialListSettings settings, CancellationToken cancellationToken)
        {
            TrialEnumerateRequest query = new TrialEnumerateRequest { EmployeeId = settings.Employee, Status = settings.All ? null : "Running" };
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

            Table table = new Table();
            foreach (string column in new[] { "ID", "Kind", "Employee", "Revision", "State", "Outcome", "Candidate", "Baseline", "Started (UTC)" }) table.AddColumn(column);
            foreach (RetuneTrial trial in page.Objects)
                table.AddRow(Markup.Escape(trial.Id), trial.Kind.ToString(), Markup.Escape(trial.EmployeeId), trial.RevisionNumber.ToString(System.Globalization.CultureInfo.InvariantCulture), trial.State.ToString(),
                    trial.Outcome?.ToString() ?? "-", trial.CandidatePassed + "/" + trial.CandidateRuns, trial.BaselinePassed + "/" + trial.BaselineRuns, trial.CreatedUtc.ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
