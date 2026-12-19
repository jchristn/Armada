namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Payload of the <c>voyage.blockers_changed</c> WebSocket event: a voyage's set of blockers changed.
    /// Clients re-read the full report with <c>GET /api/v1/voyages/{id}/blockers</c>.
    /// </summary>
    public sealed class VoyageBlockersChange
    {
        /// <summary>Voyage identifier.</summary>
        public string VoyageId { get; set; } = "";

        /// <summary>True when the voyage finished; it then has no blockers.</summary>
        public bool Finished { get; set; } = false;

        /// <summary>The main blocker's reason, or null when nothing blocks the voyage.</summary>
        public VoyageBlockerReasonEnum? MainReason { get; set; } = null;

        /// <summary>The main blocker's stage, or null.</summary>
        public string? MainMissionId { get; set; } = null;

        /// <summary>Total blockers.</summary>
        public int BlockerCount { get; set; } = 0;

        /// <summary>The report's sentence, in English.</summary>
        public string Summary { get; set; } = "";

        /// <summary>Catalog key of Summary, so a client can word it in its own language, or null.</summary>
        public string? SummaryKey { get; set; } = null;

        /// <summary>Values of the placeholders of SummaryKey, or null when it has none.</summary>
        [CollectionBound(8, Reason = "The placeholders of one sentence")]
        public Dictionary<string, string>? SummaryParams { get; set; } = null;

        /// <summary>When the report was computed.</summary>
        public DateTime ComputedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The change for a report.
        /// </summary>
        /// <param name="report">The report.</param>
        /// <returns>The change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public static VoyageBlockersChange From(VoyageBlockerReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            return new VoyageBlockersChange
            {
                VoyageId = report.VoyageId,
                Finished = report.Finished,
                MainReason = report.MainReason,
                MainMissionId = report.Blockers.Count > 0 ? report.Blockers[0].MissionId : null,
                BlockerCount = report.BlockerCount,
                Summary = report.Summary,
                SummaryKey = report.SummaryKey,
                SummaryParams = report.SummaryParams,
                ComputedUtc = report.ComputedUtc
            };
        }

        /// <summary>
        /// The identity of a report's blockers: what changes when a blocker appears, clears or changes reason. Running
        /// counts and times are not part of it.
        /// </summary>
        /// <param name="report">The report.</param>
        /// <returns>The fingerprint.</returns>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public static string Fingerprint(VoyageBlockerReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            System.Text.StringBuilder sb = new System.Text.StringBuilder(report.Finished ? "F" : "O");
            foreach (VoyageBlocker blocker in report.Blockers) sb.Append('|').Append(blocker.Reason).Append(':').Append(blocker.MissionId).Append(':').Append(blocker.DetailCode);
            return sb.ToString();
        }
    }
}
