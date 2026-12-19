namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Answer a finding.
    /// </summary>
    [Description("Answer a finding")]
    public class FindingDisposeCommand : BaseCommand<FindingDisposeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FindingDisposeSettings settings, CancellationToken cancellationToken)
        {
            Finding? finding = await PostAsync<Finding>("/api/v1/findings/" + Uri.EscapeDataString(settings.Id.Trim()) + "/dispose",
                new FindingDisposeRequest { Disposition = settings.Disposition, Reason = settings.Reason, CommitHash = settings.Commit, ObjectiveId = settings.Objective, DuplicateOfFindingId = settings.DuplicateOf }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(finding);
                return 0;
            }

            if (finding == null) return 1;
            AnsiConsole.MarkupLine(Markup.Escape(finding.Id) + " is " + finding.State + "." + (finding.DeferredObjectiveId == null ? "" : " Objective " + Markup.Escape(finding.DeferredObjectiveId) + " holds it."));
            return 0;
        }
    }
}
