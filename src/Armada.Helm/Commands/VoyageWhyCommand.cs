namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Why a voyage is not finished (R17-6.5): every blocker, the stage holding the voyage longest first, with the
    /// suggested actions. Accepts ID or title.
    /// </summary>
    [Description("Explain why a voyage is not finished")]
    public class VoyageWhyCommand : BaseCommand<VoyageShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, VoyageShowSettings settings, CancellationToken cancellationToken)
        {
            string? voyageId = settings.Id.StartsWith("vyg_", StringComparison.Ordinal) ? settings.Id : null;
            if (voyageId == null)
            {
                EnumerationResult<Voyage>? all = await GetAllAsync<Voyage>("/api/v1/voyages").ConfigureAwait(false);
                voyageId = all?.Objects == null ? null : EntityResolver.ResolveVoyage(all.Objects, settings.Id)?.Id;
            }

            VoyageBlockerReport? report = voyageId == null ? null : await GetAsync<VoyageBlockerReport>($"/api/v1/voyages/{voyageId}/blockers").ConfigureAwait(false);
            if (report == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Voyage not found:[/] {Markup.Escape(settings.Id)}");
                AnsiConsole.MarkupLine("List voyages with [green]armada voyage list[/].");
                return 1;
            }

            AnsiConsole.MarkupLine($"[bold]{Markup.Escape(report.VoyageId)}[/] [dim]({StatusWords.Name(report.VoyageStatus.ToString())})[/]");
            AnsiConsole.MarkupLine((report.MainReason.HasValue ? "[gold1]" : "[green]") + Markup.Escape(report.Summary) + "[/]");
            if (report.Blockers.Count == 0) return 0;

            string title = report.BlockerCount > report.Blockers.Count ? $"Blockers ({report.Blockers.Count} of {report.BlockerCount})" : "Blockers";
            Table table = TableRenderer.CreateTable(title, null);
            table.AddColumn("[bold]Reason[/]");
            table.AddColumn("[bold]Stage[/]");
            table.AddColumn("[bold]Since[/]");
            table.AddColumn("[bold]Detail[/]");
            foreach (VoyageBlocker blocker in report.Blockers)
            {
                string since = Age(report.ComputedUtc - blocker.SinceUtc)
                    + (blocker.EstimatedClearUtc.HasValue ? "\n[dim]clears " + blocker.EstimatedClearUtc.Value.ToString("HH:mm", CultureInfo.InvariantCulture) + " UTC[/]" : "");
                string stage = blocker.MissionId == null ? "-" : Markup.Escape(blocker.MissionTitle ?? blocker.MissionId) + "\n[dim]" + Markup.Escape(blocker.MissionId) + "[/]";
                table.AddRow($"[{Color(blocker.Reason)}]{blocker.Reason}[/]", stage, since, Markup.Escape(blocker.Summary));
            }
            AnsiConsole.Write(table);

            List<string> hints = new List<string>();
            foreach (VoyageBlocker blocker in report.Blockers)
            {
                if (blocker.MissionId == null) continue;
                foreach (VoyageBlockerAction action in blocker.Actions)
                {
                    string? line = action.Kind == VoyageBlockerActionEnum.EditVessel
                        ? "Let the vessel run more voyages at once: [green]PUT " + Markup.Escape(action.Path) + "[/] with MaxParallelVoyages"
                        : Hint(action.Kind, blocker.MissionId);
                    if (line != null && !hints.Contains(line)) hints.Add(line);
                }
            }
            if (hints.Count > 0)
            {
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine("[dim]Suggested actions:[/]");
                foreach (string hint in hints) AnsiConsole.MarkupLine("  " + hint);
            }
            return 0;
        }

        private static string? Hint(VoyageBlockerActionEnum kind, string missionId)
        {
            string id = Markup.Escape(missionId);
            switch (kind)
            {
                case VoyageBlockerActionEnum.RetryLanding: return $"Retry landing: [green]POST /api/v1/missions/{id}/retry-landing[/]";
                case VoyageBlockerActionEnum.ReleaseHold: return $"Approve the review: [green]POST /api/v1/missions/{id}/review/approve[/]";
                case VoyageBlockerActionEnum.RestartStage: return $"[green]armada mission restart {id}[/]";
                case VoyageBlockerActionEnum.ExtendBudget: return $"[green]armada mission restart {id} --stage-budget <minutes>[/]";
                case VoyageBlockerActionEnum.ChooseCaptain: return $"[green]armada mission restart {id} --captain <captain>[/]";
                default: return null;
            }
        }

        private static string Color(VoyageBlockerReasonEnum reason)
        {
            switch (reason)
            {
                case VoyageBlockerReasonEnum.LandingFailed:
                case VoyageBlockerReasonEnum.NoEligibleCaptain:
                case VoyageBlockerReasonEnum.PausedForPerson:
                case VoyageBlockerReasonEnum.OverBudget:
                    return "red";
                case VoyageBlockerReasonEnum.HeldForReview:
                case VoyageBlockerReasonEnum.WaitingForApproval:
                case VoyageBlockerReasonEnum.AwaitingAnswer:
                case VoyageBlockerReasonEnum.BackingOff:
                case VoyageBlockerReasonEnum.RecoveryPending:
                    return "gold1";
                default:
                    return "dodgerblue1";
            }
        }

        private static string Age(TimeSpan age)
        {
            if (age.TotalMinutes < 1) return Math.Max(0, (int)age.TotalSeconds).ToString(CultureInfo.InvariantCulture) + " s";
            if (age.TotalHours < 1) return ((int)age.TotalMinutes).ToString(CultureInfo.InvariantCulture) + " min";
            if (age.TotalDays < 1) return age.TotalHours.ToString("0.#", CultureInfo.InvariantCulture) + " h";
            return age.TotalDays.ToString("0.#", CultureInfo.InvariantCulture) + " d";
        }
    }
}
