namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Models;

    /// <summary>
    /// Renders a mission's attempt history (RS-12.9): recovery counters, tier-up state, and one row per attempt with
    /// its captain, model, disposition, failure kind, repair, tier-up, Judge verdict and duration.
    /// </summary>
    public static class MissionAttemptsText
    {
        /// <summary>
        /// Write the attempt history into a document.
        /// </summary>
        /// <param name="doc">Target document.</param>
        /// <param name="history">Attempt history, or null when it has not loaded.</param>
        /// <param name="tr">Localizer.</param>
        /// <returns>The document.</returns>
        /// <exception cref="ArgumentNullException">When doc or tr is null.</exception>
        public static OpsDocument Build(OpsDocument doc, MissionAttemptHistory? history, Func<string, string> tr)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));
            if (tr == null) throw new ArgumentNullException(nameof(tr));
            if (history == null) return doc;

            doc.Section("Recovery");
            doc.Field("Tier", history.Tier == null ? "-" : tr(history.Tier.Value.ToString()));
            string tierUps = history.TierUpCount.ToString(CultureInfo.InvariantCulture);
            if (!String.IsNullOrEmpty(history.TieredUpFromModel)) tierUps += " (" + tr("from") + " " + history.TieredUpFromModel + ")";
            doc.Field("Tier-ups", tierUps);
            doc.Field("Redispatches", history.RedispatchAttempts.ToString(CultureInfo.InvariantCulture));
            doc.Field("Output repairs", history.OutputRepairAttempts.ToString(CultureInfo.InvariantCulture));
            doc.Field("No-op redispatches", history.NoOpRedispatchAttempts.ToString(CultureInfo.InvariantCulture));
            doc.Field("Stall recoveries", history.StallRecoveryAttempts.ToString(CultureInfo.InvariantCulture));
            doc.Field("Model timeouts", history.ModelTimeoutRecoveries.ToString(CultureInfo.InvariantCulture));
            doc.Field("Process exits", history.ProcessExitRecoveries.ToString(CultureInfo.InvariantCulture));
            doc.Field("Admiral restarts", history.AdmiralRestartRecoveries.ToString(CultureInfo.InvariantCulture));
            doc.Field("Host losses", history.HostLostRecoveries.ToString(CultureInfo.InvariantCulture));

            doc.Section("Attempts", history.Attempts.Count.ToString(CultureInfo.InvariantCulture));
            if (history.Attempts.Count == 0)
            {
                doc.Note("No attempts recorded yet.");
                return doc;
            }

            List<IList<string>> rows = new List<IList<string>>();
            List<string?> details = new List<string?>();
            foreach (MissionAttempt a in history.Attempts)
            {
                rows.Add(new List<string>
                {
                    a.Attempt.ToString(CultureInfo.InvariantCulture) + (a.ReworkRound > 0 ? " r" + a.ReworkRound.ToString(CultureInfo.InvariantCulture) : ""),
                    a.CaptainName ?? a.CaptainId ?? "-",
                    a.Model ?? "-",
                    tr(a.Disposition.ToString()),
                    a.FailureKind == null ? "-" : tr(a.FailureKind.Value.ToString()),
                    tr(Repair(a)),
                    a.TieredUp ? tr("Yes") : "",
                    a.JudgeVerdict ?? "",
                    Duration(a.DurationMs)
                });
                List<string> extra = new List<string>();
                if (a.RuntimeFailureKind.HasValue) extra.Add(tr("Runtime exit") + ": " + tr(a.RuntimeFailureKind.Value.ToString()));
                if (!String.IsNullOrEmpty(a.FailureReason)) extra.Add(a.FailureReason!);
                if (a.TieredUp && !String.IsNullOrEmpty(a.NextCaptainId)) extra.Add(tr("Tiered up to") + " " + a.NextCaptainId);
                details.Add(extra.Count == 0 ? null : String.Join(Environment.NewLine, extra));
            }

            doc.TableWithDetails(
                new List<string> { tr("#"), tr("Captain"), tr("Model"), tr("Disposition"), tr("Failure"), tr("Repair"), tr("TieredUp"), tr("Judge"), tr("Duration") },
                rows, details, 28);
            return doc;
        }

        /// <summary>
        /// The repair label for an attempt: the contract repair kind, OutputRepair for an output-repair relaunch, or empty.
        /// </summary>
        /// <param name="attempt">Attempt.</param>
        /// <returns>The label.</returns>
        /// <exception cref="ArgumentNullException">When attempt is null.</exception>
        public static string Repair(MissionAttempt attempt)
        {
            if (attempt == null) throw new ArgumentNullException(nameof(attempt));
            if (attempt.ContractRepairKind.HasValue && attempt.ContractRepairKind.Value.ToString() != "None") return attempt.ContractRepairKind.Value.ToString();
            return attempt.IsRepair ? "OutputRepair" : "";
        }

        private static string Duration(long? ms)
        {
            if (!ms.HasValue) return "";
            TimeSpan span = TimeSpan.FromMilliseconds(ms.Value);
            return span.TotalHours >= 1
                ? span.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
                : span.ToString(@"m\:ss", CultureInfo.InvariantCulture);
        }
    }
}
