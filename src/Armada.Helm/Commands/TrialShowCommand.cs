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
    /// Show a trial or shadow run.
    /// </summary>
    [Description("Show a trial or shadow run")]
    public class TrialShowCommand : BaseCommand<TrialIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TrialIdSettings settings, CancellationToken cancellationToken)
        {
            RetuneTrial? trial = await GetAsync<RetuneTrial>("/api/v1/trials/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(trial);
                return 0;
            }

            if (trial == null) return 1;
            AnsiConsole.MarkupLine(Markup.Escape(trial.Id) + ": " + trial.Kind + " of revision " + trial.RevisionNumber + " of " + Markup.Escape(trial.EmployeeId) + ", " + trial.State + (trial.Outcome.HasValue ? " (" + trial.Outcome + ")" : "") + ".");
            AnsiConsole.MarkupLine("Candidate " + trial.CandidatePassed + "/" + trial.CandidateRuns + ", baseline " + trial.BaselinePassed + "/" + trial.BaselineRuns + ".");
            if (trial.Summary != null) AnsiConsole.MarkupLine(Markup.Escape(trial.Summary));
            return 0;
        }
    }
}
