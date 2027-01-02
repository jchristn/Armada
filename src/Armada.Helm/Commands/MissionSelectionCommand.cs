namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>Inspect scoped selection evidence through the same API used by web and native clients.</summary>
    [Description("Inspect why a captain was selected or preview a Pending mission")]
    public sealed class MissionSelectionCommand : BaseCommand<MissionSelectionSettings>
    {
        private readonly Dictionary<string, string> _LoginText = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, MissionSelectionSettings settings, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await EnsureServerAsync().ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            PagedQuery paging = settings.ApplyPaging(new PagedQuery(), 25);
            if (settings.History)
            {
                EnumerationResult<CaptainSelectionDecisionView>? history = await CallAsync(client => client.CaptainSelection.GetHistoryAsync(settings.MissionId,
                    settings.ApplyPaging(new CaptainSelectionHistoryQuery { Outcome = settings.Outcome }, 25), cancellationToken)).ConfigureAwait(false);
                if (IsJsonMode(settings)) { WriteJson(history); return history == null ? 1 : 0; }
                if (history == null) return 1;
                TableRenderer.RenderPaginationHeader(history);
                Table table = TableRenderer.CreateTable("Selection history");
                table.AddColumn("Decision"); table.AddColumn("Time (UTC)"); table.AddColumn("Outcome"); table.AddColumn("Strategy"); table.AddColumn("Details");
                foreach (CaptainSelectionDecisionView row in history.Objects)
                    table.AddRow(Markup.Escape(row.Id), row.EvaluatedUtc.ToString("u", CultureInfo.InvariantCulture),
                        Markup.Escape(row.Outcome + (row.Trigger == CaptainSelectionTriggers.Redispatch ? " (" + UsageSelectionText.Get("usageSelection.redispatch") + ")" : "")),
                        Markup.Escape(CaptainTargetText.StrategyLabel(row.EffectiveStrategy ?? row.Strategy)), Markup.Escape(SelectionReasonText.For(row.ReasonCode)));
                AnsiConsole.Write(table);
                return 0;
            }
            if (settings.Preview)
            {
                CaptainSelectionPreview? preview = await CallAsync(client => client.CaptainSelection.PreviewAsync(settings.MissionId, paging, cancellationToken)).ConfigureAwait(false);
                if (IsJsonMode(settings)) { WriteJson(preview); return preview == null ? 1 : 0; }
                if (preview == null) return 1;
                AnsiConsole.MarkupLine(Markup.Escape(SelectionReasonText.For(preview.ReasonCode)));
                Table previewFacts = TableRenderer.CreateTable("Target");
                previewFacts.AddColumn("Field"); previewFacts.AddColumn("Value");
                await AddTargetRowsAsync(previewFacts, preview.Target, preview.TargetSource, preview.EffectiveStrategy ?? preview.Strategy, preview.StrategySource,
                    preview.SelectedLoginId, preview.SelectedBand, preview.SelectedAvailablePercent).ConfigureAwait(false);
                AnsiConsole.Write(previewFacts);
                // A mission that cannot be previewed (for example not Pending) has no comparison; skip the empty table.
                if (preview.Candidates.TotalRecords > 0) await RenderCandidatesAsync(preview.Candidates).ConfigureAwait(false);
                return 0;
            }
            CaptainSelectionDecisionDetail? detail;
            if (settings.DecisionId != null)
            {
                detail = await CallAsync(client => client.CaptainSelection.GetDecisionAsync(settings.DecisionId, settings.TenantId, paging, cancellationToken)).ConfigureAwait(false);
                if (detail != null && detail.Decision.MissionId != settings.MissionId) throw new InvalidOperationException("The selected decision does not belong to this mission.");
                if (IsJsonMode(settings)) { WriteJson(detail); return detail == null ? 1 : 0; }
            }
            else
            {
                CaptainSelectionSummary? summary = await CallAsync(client => client.CaptainSelection.GetAsync(settings.MissionId, cancellationToken)).ConfigureAwait(false);
                if (IsJsonMode(settings)) { WriteJson(summary); return summary == null ? 1 : 0; }
                if (summary == null) return 1;
                AnsiConsole.MarkupLine(Markup.Escape("Server setting: " + summary.CurrentMode + ", " + CaptainTargetText.StrategyLabel(summary.CurrentStrategy)));
                if (summary.Recovery != null) AnsiConsole.MarkupLine(Markup.Escape(DescribeRecovery(summary.Recovery)));
                CaptainSelectionDecisionView? current = summary.CurrentAttempt ?? summary.LatestDecision;
                if (current == null) { AnsiConsole.MarkupLine(Markup.Escape(UsageSelectionText.Get("usageSelection.noHistory"))); return 0; }
                if (summary.CurrentAttempt == null) AnsiConsole.MarkupLine("[dim]Latest retained decision; no selection was recorded for the current attempt.[/]");
                detail = await CallAsync(client => client.CaptainSelection.GetDecisionAsync(current.Id, current.TenantId, paging, cancellationToken)).ConfigureAwait(false);
            }
            if (detail == null) return 1;
            CaptainSelectionDecisionView decision = detail.Decision;
            Table facts = TableRenderer.CreateTable("Captain selection");
            facts.AddColumn("Field"); facts.AddColumn("Value");
            facts.AddRow("Decision", Markup.Escape(decision.Id));
            facts.AddRow("Selected captain", Markup.Escape(decision.SelectedCaptainName ?? decision.SelectedCaptainId ?? "Not selected"));
            facts.AddRow("Intended model", Markup.Escape(decision.IntendedModel ?? "Unknown"));
            facts.AddRow("Runtime-reported model", Markup.Escape(decision.ReportedModel ?? "Unknown"));
            facts.AddRow("Mode", Markup.Escape(decision.Mode.ToString()));
            facts.AddRow("Selected at (UTC)", decision.EvaluatedUtc.ToString("u", CultureInfo.InvariantCulture));
            await AddTargetRowsAsync(facts, decision.Target, decision.TargetSource, decision.EffectiveStrategy ?? decision.Strategy, decision.StrategySource,
                decision.SelectedLoginId, decision.SelectedBand, decision.SelectedAvailablePercent).ConfigureAwait(false);
            facts.AddRow("Details", Markup.Escape(decision.Mode == Armada.Core.Enums.UsageSelectionModeEnum.Observe && decision.Outcome == CaptainSelectionOutcomes.Admitted ? UsageSelectionText.Get("usageSelection.observeChoice") : SelectionReasonText.For(decision.ReasonCode)));
            AnsiConsole.Write(facts);
            await RenderCandidatesAsync(detail.Candidates).ConfigureAwait(false);
            RenderOmitted(detail.OmittedCandidates);
            return 0;
        }

        private async Task AddTargetRowsAsync(Table table, CaptainTarget? target, CaptainTargetSourceEnum? targetSource, CaptainSelectionStrategyEnum strategy,
            CaptainTargetSourceEnum? strategySource, string? loginId, UsageSelectionBandEnum? band, double? availablePercent)
        {
            string? targetName = null;
            if (target?.LoginId != null) targetName = await LoginTextAsync(target.LoginId).ConfigureAwait(false);
            table.AddRow("Target", Markup.Escape(CaptainTargetText.Describe(target, targetName) + (target != null && targetSource.HasValue ? " from the " + SourceText(targetSource.Value) : "")));
            table.AddRow("Strategy", Markup.Escape(CaptainTargetText.StrategyLabel(strategy) + " (from the " + SourceText(strategySource ?? CaptainTargetSourceEnum.Server) + ")"));
            table.AddRow("Login", Markup.Escape(loginId == null ? "Host default login" : await LoginTextAsync(loginId).ConfigureAwait(false)));
            string left = availablePercent.HasValue ? availablePercent.Value.ToString("0.#", CultureInfo.InvariantCulture) + "% left" : "remaining allowance unknown";
            table.AddRow("Band", Markup.Escape((band.HasValue ? band.Value.ToString() : "Unknown") + ", " + left));
        }

        private async Task<string> LoginTextAsync(string loginId)
        {
            if (_LoginText.TryGetValue(loginId, out string? cached)) return cached;
            try
            {
                RuntimeLogin? login = await GetAsync<RuntimeLogin>("/api/v1/runtime-logins/" + Uri.EscapeDataString(loginId)).ConfigureAwait(false);
                if (login != null)
                {
                    string text = RuntimeLoginRendering.IdentityWithName(login);
                    _LoginText[loginId] = text;
                    return text;
                }
            }
            catch (System.Net.Http.HttpRequestException)
            {
                // The decision names the login even when the caller cannot read it (or it was deleted).
            }

            return loginId;
        }

        private static string SourceText(CaptainTargetSourceEnum source)
        {
            switch (source)
            {
                case CaptainTargetSourceEnum.Mission: return "mission";
                case CaptainTargetSourceEnum.Voyage: return "voyage assignment";
                case CaptainTargetSourceEnum.Stage: return "pipeline stage";
                case CaptainTargetSourceEnum.Employee: return "employee";
                case CaptainTargetSourceEnum.Executive: return "employee that asked for the work";
                default: return "server setting";
            }
        }

        private static void RenderOmitted(List<CaptainSelectionOmittedReason>? omitted)
        {
            if (omitted == null || omitted.Count == 0) return;
            int total = omitted.Sum(row => row.Count);
            AnsiConsole.MarkupLine(Markup.Escape(UsageSelectionText.Get("usageSelection.omitted").Replace("{{count}}", total.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)));
            foreach (CaptainSelectionOmittedReason row in omitted)
                AnsiConsole.MarkupLine("  " + Markup.Escape(row.Count.ToString(CultureInfo.InvariantCulture).PadLeft(6) + "  " + SelectionReasonText.For(row.ReasonCode)));
            AnsiConsole.MarkupLine("[dim]" + Markup.Escape(UsageSelectionText.Get("usageSelection.omittedHint")) + "[/]");
        }

        /// <summary>One-line English summary of a mission's recovery permissions.</summary>
        /// <param name="recovery">Recovery record, or null.</param>
        /// <returns>Summary text.</returns>
        public static string DescribeRecovery(UsageSelectionRecovery? recovery)
        {
            if (recovery == null) return "Recovery permissions: none recorded (revision 0).";
            return "Recovery permissions revision " + recovery.Revision.ToString(CultureInfo.InvariantCulture) + ": "
                + UsageSelectionText.Get(recovery.AllowFallback ? "usageSelection.recovery.fallbackOn" : "usageSelection.recovery.fallbackOff") + ", "
                + UsageSelectionText.Get(recovery.ReserveException ? "usageSelection.recovery.reserveOn" : "usageSelection.recovery.reserveOff")
                + ". Reason: " + recovery.Reason;
        }

        private async Task RenderCandidatesAsync(EnumerationResult<CaptainSelectionCandidateView> page)
        {
            Dictionary<string, string> logins = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string loginId in page.Objects.Where(r => !String.IsNullOrEmpty(r.LoginId)).Select(r => r.LoginId!).Distinct(StringComparer.Ordinal))
                logins[loginId] = await LoginTextAsync(loginId).ConfigureAwait(false);
            TableRenderer.RenderPaginationHeader(page);
            Table table = TableRenderer.CreateTable("Captain comparison");
            table.AddColumn(new TableColumn("Captain / model").Width(26)); table.AddColumn(new TableColumn("State").Width(12)); table.AddColumn("Details");
            foreach (CaptainSelectionCandidateView row in page.Objects)
            {
                string state = row.ActualSelection ? "Selected" : row.HypotheticalSelection ? "Proposed" : row.Band.ToString();
                string available = row.AvailablePercent.HasValue ? row.AvailablePercent.Value.ToString("0.#", CultureInfo.InvariantCulture) + "%" : "Unknown";
                string loss = String.IsNullOrEmpty(row.LossReasonCode) ? "" : "\nLost because: " + SelectionReasonText.For(row.LossReasonCode);
                string login = String.IsNullOrEmpty(row.LoginId) ? "host default login" : logins.TryGetValue(row.LoginId!, out string? text) ? text : row.LoginId!;
                table.AddRow(Markup.Escape((row.CaptainName ?? row.CaptainId) + "\n" + (row.Model ?? "Unknown") + "\n" + login), Markup.Escape(state),
                    Markup.Escape(SelectionReasonText.For(row.ReasonCode) + CapacityLine(row) + "\nEffective headroom: " + available + loss));
            }
            AnsiConsole.Write(table);
        }

        // R17-1.4: "4 of 4 mission slots in use" and the expected free slot under an AtCapacity reason.
        private static string CapacityLine(CaptainSelectionCandidateView row)
        {
            string detail = UsageSelectionText.CapacityDetail(row);
            return detail.Length == 0 ? "" : "\n" + detail;
        }
    }
}
