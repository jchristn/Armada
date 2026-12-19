namespace Armada.Helm.Commands
{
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
    /// Try a draft revision of an employee as a trial or shadow run.
    /// </summary>
    [Description("Try a draft revision of an employee as a trial or shadow run")]
    public class TrialStartCommand : EmployeeCommandBase<TrialStartSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TrialStartSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }
            RetuneTrialOptions options = new RetuneTrialOptions { Kind = settings.Shadow ? Armada.Core.Enums.RetuneTrialKindEnum.Shadow : Armada.Core.Enums.RetuneTrialKindEnum.Trial };
            if (settings.Share.HasValue) options.SharePercent = settings.Share.Value;
            if (settings.Missions.HasValue)
            {
                if (settings.Shadow) options.ReplayCount = settings.Missions.Value;
                else options.WindowMissions = settings.Missions.Value;
            }

            TrialStartRequest request = new TrialStartRequest { RevisionNumber = settings.Revision, Options = options, Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim() };
            RetuneTrial? trial = await PostAsync<RetuneTrial>(PathOf(employee) + "/trials", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(trial);
                return 0;
            }

            if (trial == null) return 1;
            OrganizationWords.WriteTrial(trial, await ReadNamesAsync(new[] { trial.EmployeeId }).ConfigureAwait(false));
            AnsiConsole.MarkupLine(trial.Kind == RetuneTrialKindEnum.Shadow
                ? "It replays missions that are already done and changes nothing in your repositories. Its work keeps the revision in use meanwhile."
                : "The new revision gets " + trial.SharePercent + " percent of this employee's next missions, until it has run " + trial.WindowMissions + ". The rest keep the revision in use.");
            AnsiConsole.MarkupLine("Watch it with: armada trial show " + Markup.Escape(trial.Id));
            return 0;
        }
    }
}
