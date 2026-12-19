namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What an employee files as a report (file_report).
    /// </summary>
    public class ReportFiling
    {
        /// <summary>
        /// Kind: Status, Incident, Decision, Handoff or Brief. A Brief is filed by a root executive.
        /// </summary>
        public ReportKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Health: Healthy, AtRisk, Unhealthy or Unknown.
        /// </summary>
        public ReportHealthEnum? Health { get; set; } = null;

        /// <summary>
        /// Audience: Manager (the default), Chain or Owner.
        /// </summary>
        public ReportAudienceEnum? Audience { get; set; } = null;

        /// <summary>
        /// Title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Body.
        /// </summary>
        public string? Body { get; set; } = null;

        /// <summary>
        /// Numbers the filer gives.
        /// </summary>
        [CollectionBound(Report.MaxEntries)]
        public List<ReportMetric>? Metrics { get; set; } = null;

        /// <summary>
        /// Issues.
        /// </summary>
        [CollectionBound(Report.MaxEntries)]
        public List<string>? Issues { get; set; } = null;

        /// <summary>
        /// Decisions.
        /// </summary>
        [CollectionBound(Report.MaxEntries)]
        public List<string>? Decisions { get; set; } = null;

        /// <summary>
        /// The wake that files it, or null (set by the wake's run).
        /// </summary>
        public string? WakeId { get; set; } = null;
    }
}
