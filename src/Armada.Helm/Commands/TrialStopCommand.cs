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
    /// Stop a trial or shadow run early; its revision is rolled back.
    /// </summary>
    [Description("Stop a trial or shadow run early; its revision is rolled back")]
    public class TrialStopCommand : BaseCommand<TrialStopSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TrialStopSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Stop trial " + settings.Id + "?",
                "The new revision gets no more work, and every mission uses the revision that was in use before.")) return 1;

            TrialStopRequest request = new TrialStopRequest { Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim() };
            RetuneTrial? trial = await PostAsync<RetuneTrial>("/api/v1/trials/" + Uri.EscapeDataString(settings.Id) + "/stop", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(trial);
                return 0;
            }

            if (trial == null) return 1;
            OrganizationWords.WriteTrial(trial, await ReadNamesAsync(new[] { trial.EmployeeId }).ConfigureAwait(false));
            AnsiConsole.MarkupLine("The new revision gets no more work. Every mission uses the revision that was in use before.");
            return 0;
        }
    }
}
