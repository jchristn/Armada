namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a lineage took, counted from its records (AG-7.13). A root counts everything under it. It is stored when the lineage closes; for an open lineage it is counted on request and Final is false.
    /// </summary>
    public class LineageRetrospective
    {
        /// <summary>
        /// Retrospective id (rtp_). A retune may cite it as evidence.
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.RetrospectiveIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The lineage.
        /// </summary>
        public string LineageId { get; set; } = "";

        /// <summary>
        /// Its root.
        /// </summary>
        public string RootLineageId { get; set; } = "";

        /// <summary>
        /// The executive it ran under, or null.
        /// </summary>
        public string? RootEmployeeId { get; set; } = null;

        /// <summary>
        /// Whether the lineage was closed when it was counted.
        /// </summary>
        public bool Final { get; set; } = false;

        /// <summary>
        /// Lineages it counts: one, or a root with all that it caused.
        /// </summary>
        public long Lineages { get; set; } = 1;

        /// <summary>
        /// Missions.
        /// </summary>
        public long Missions { get; set; } = 0;

        /// <summary>
        /// Missions that failed.
        /// </summary>
        public long MissionsFailed { get; set; } = 0;

        /// <summary>
        /// Turns of executives and managers.
        /// </summary>
        public long Turns { get; set; } = 0;

        /// <summary>
        /// Times a review sent work back: the highest round of each voyage, added up.
        /// </summary>
        public long ReworkRounds { get; set; } = 0;

        /// <summary>
        /// The findings, by what became of them.
        /// </summary>
        public RetrospectiveFindings Findings { get; set; } = new RetrospectiveFindings();

        /// <summary>
        /// Findings that a manager or a person had to decide.
        /// </summary>
        public long Disputes { get; set; } = 0;

        /// <summary>
        /// Questions passed up.
        /// </summary>
        public long Escalations { get; set; } = 0;

        /// <summary>
        /// Guards that tripped.
        /// </summary>
        public long GuardTrips { get; set; } = 0;

        /// <summary>
        /// Times a person decided or stepped in.
        /// </summary>
        public long AttentionActs { get; set; } = 0;

        /// <summary>
        /// How long those decisions waited for a person, in milliseconds, added up.
        /// </summary>
        public long AttentionWaitedMs { get; set; } = 0;

        /// <summary>
        /// Input and output tokens.
        /// </summary>
        public long Tokens { get; set; } = 0;

        /// <summary>
        /// The employees whose missions or findings it counts.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "Capped by LineageRetrospectiveService")]
        public List<string> EmployeeIds { get; set; } = new List<string>();

        /// <summary>
        /// When the lineage opened (UTC).
        /// </summary>
        public DateTime OpenedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it closed, or when an open one was counted (UTC).
        /// </summary>
        public DateTime ClosedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Time from opening to closing, in milliseconds.
        /// </summary>
        public long ElapsedMs => Math.Max(0, (long)(ClosedUtc - OpenedUtc).TotalMilliseconds);

        /// <summary>
        /// When it was counted (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
