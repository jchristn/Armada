namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Tui.Screens.Plans;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Check whether a draft plan fits, without dispatching it. Exits 0 when it does and 1 when it does not, so a build can
    /// run it.
    /// </summary>
    [Description("Check whether a draft plan fits; exits 1 when it does not")]
    public class PlanFitCommand : BaseCommand<PlanFitSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, PlanFitSettings settings, CancellationToken cancellationToken)
        {
            ArchitectPlan plan;
            try
            {
                plan = PlanDocument.Read(await System.IO.File.ReadAllTextAsync(settings.File, cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(settings.File + ": " + ex.Message) + "[/]");
                return 1;
            }

            PlanFitReport? report = await PostAsync<PlanFitReport>("/api/v1/plans/fit/preview", new PlanFitPreviewRequest
            {
                Plan = plan,
                VesselId = String.IsNullOrWhiteSpace(settings.Vessel) ? null : settings.Vessel.Trim(),
                Executive = String.IsNullOrWhiteSpace(settings.Executive) ? null : settings.Executive.Trim()
            }).ConfigureAwait(false);
            if (report == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteJson(report);
                return report.Fits ? 0 : 1;
            }

            Table table = new Table().AddColumns("Slice", "Title", "Employee", "On", "Estimate", "Fit");
            foreach (SliceFit slice in report.Slices)
            {
                string on = slice.CaptainTarget != null ? CaptainTargetText.Describe(slice.CaptainTarget) : slice.Tier.HasValue ? slice.Tier.Value + " or above" + (slice.TierFromEnvelope ? " (cheapest that fits)" : "") : "any captain";
                string estimate = slice.Estimate == null ? "-" : EnvelopeScopes.DescribeLimits(slice.Estimate.Files, slice.Estimate.Steps, slice.Estimate.ContextTokens);
                table.AddRow(slice.Slice.ToString(), Markup.Escape(slice.Title ?? ""), Markup.Escape(slice.EmployeeName ?? "(the stage's employee)"), Markup.Escape(on), Markup.Escape(estimate), PlanSliceText.Fit(slice.Result));
            }

            AnsiConsole.Write(table);
            foreach (SliceFit slice in report.Slices.Where(s => s.Result != SliceFitResultEnum.Fits && s.Reasons.Count > 0)) AnsiConsole.MarkupLine("Slice " + slice.Slice + ": " + Markup.Escape(String.Join("; ", slice.Reasons.Select(r => r.TrimEnd('.')))));
            foreach (PlanSliceFinding finding in report.Findings) HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(finding.ToString()) + "[/]");
            foreach (string error in report.ContractErrors) HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(error) + "[/]");
            AnsiConsole.MarkupLine((report.Fits ? "[green]Fits.[/] " : "[red]Does not fit.[/] ") + Markup.Escape(report.Summary));
            return report.Fits ? 0 : 1;
        }
    }
}
