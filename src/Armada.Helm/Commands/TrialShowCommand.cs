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
    using Armada.Helm.Rendering;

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
            OrganizationWords.WriteTrial(trial, await ReadNamesAsync(new[] { trial.EmployeeId }).ConfigureAwait(false));
            return 0;
        }
    }
}
