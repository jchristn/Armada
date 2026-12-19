namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Measure which planted defects the employees that check work catch. Shows what runs and roughly what it uses, then asks.
    /// </summary>
    [Description("Measure which planted defects the employees that check work catch")]
    public class BatteryReviewersCommand : BaseCommand<BatteryReviewersSettings>
    {
        private const string _Path = "/api/v1/battery/reviewer-runs";

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BatteryReviewersSettings settings, CancellationToken cancellationToken)
        {
            ReviewerBatteryRequest request = new ReviewerBatteryRequest { Employees = settings.Employees.ToList(), RunCount = settings.Runs, Preview = true };
            if (settings.Captains.Length > 0)
            {
                List<Captain> captains = (await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false)).Objects;
                foreach (string wanted in settings.Captains)
                {
                    Captain? captain = captains.FirstOrDefault(c => c.Id == wanted) ?? captains.FirstOrDefault(c => String.Equals(c.Name, wanted, StringComparison.OrdinalIgnoreCase));
                    if (captain == null)
                    {
                        HelmConsole.Error.MarkupLine("[red]Captain not found: " + Markup.Escape(wanted) + "[/]");
                        return 1;
                    }

                    request.CaptainIds.Add(captain.Id);
                }
            }

            ReviewerBatteryResult? plan = await PostAsync<ReviewerBatteryResult>(_Path, request).ConfigureAwait(false);
            if (plan == null) return 1;
            if (!IsJsonMode(settings)) TrackRecordRendering.WritePlan(plan);
            bool nothing = plan.Runs.All(r => r.SkippedReason != null);
            if (settings.DryRun || nothing)
            {
                if (IsJsonMode(settings)) WriteJson(plan);
                else AnsiConsole.MarkupLine(nothing ? "[gold1]Nothing to start.[/]" : "Nothing was started. Leave out --dry-run to start it.");
                return settings.DryRun || !nothing ? 0 : 1;
            }

            if (!settings.Yes && !ConfirmOrExplain("Start this measurement?", "start this measurement")) return 1;
            request.Preview = false;
            request.CreateFixtureVessel = true;
            ReviewerBatteryResult? started = await PostAsync<ReviewerBatteryResult>(_Path, request).ConfigureAwait(false);
            if (started == null) return 1;
            if (IsJsonMode(settings)) WriteJson(started);
            else AnsiConsole.MarkupLine("[green]Queued.[/] Follow it with: armada battery runs. The results come to: armada employee show " + Markup.Escape(TrackRecordRendering.Argument(started.Runs[0].EmployeeName)));
            return 0;
        }
    }
}
