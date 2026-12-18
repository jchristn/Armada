namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A trial or a shadow run of a draft revision (trl_). A trial gives the revision a share of the employee's real missions
    /// for a window; a shadow run replays past missions, or a battery pack, against it with every writing tool refused. Under
    /// the number rules it ends Better (the revision is promoted), Worse (it is rolled back) or Inconclusive, where a
    /// self-initiated retune keeps the revision in use and one a person directed stands.
    /// </summary>
    public class RetuneTrial
    {
        /// <summary>
        /// Trial id (trl_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.RetuneTrialIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee whose revision is tried.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Trial or Shadow.
        /// </summary>
        public RetuneTrialKindEnum Kind { get; set; } = RetuneTrialKindEnum.Trial;

        /// <summary>
        /// Running, Finished or Stopped.
        /// </summary>
        public RetuneTrialStateEnum State { get; set; } = RetuneTrialStateEnum.Running;

        /// <summary>
        /// What it showed, once it ended.
        /// </summary>
        public RetuneTrialOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// The draft revision tried.
        /// </summary>
        public string RevisionId { get; set; } = "";

        /// <summary>
        /// Its number.
        /// </summary>
        public int RevisionNumber { get; set; } = 0;

        /// <summary>
        /// The revision in use when it started, which it is compared with.
        /// </summary>
        public string? BaselineRevisionId { get; set; } = null;

        /// <summary>
        /// Origin of the retune: PersonDirected stands when the result is inconclusive, SelfInitiated does not.
        /// </summary>
        public EmployeeRevisionOriginEnum Origin { get; set; } = EmployeeRevisionOriginEnum.SelfInitiated;

        /// <summary>
        /// Trial: share of missions under the revision, in percent.
        /// </summary>
        public int SharePercent { get; set; } = 20;

        /// <summary>
        /// Trial: finished missions under the revision that end it.
        /// </summary>
        public int WindowMissions { get; set; } = 10;

        /// <summary>
        /// Trial: when it ends whatever it counted (UTC).
        /// </summary>
        public DateTime? DeadlineUtc { get; set; } = null;

        /// <summary>
        /// Shadow: the past missions replayed.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<string> SourceMissionIds { get; set; } = new List<string>();

        /// <summary>
        /// Shadow: the battery pack replayed, if one was.
        /// </summary>
        public string? PackId { get; set; } = null;

        /// <summary>
        /// Shadow: the voyage that holds the replays.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Finished missions under the revision.
        /// </summary>
        public int CandidateRuns { get; set; } = 0;

        /// <summary>
        /// Of those, the ones that passed.
        /// </summary>
        public int CandidatePassed { get; set; } = 0;

        /// <summary>
        /// Finished missions it is compared with: under the revision in use since the start, or, for a shadow run, the
        /// originals.
        /// </summary>
        public int BaselineRuns { get; set; } = 0;

        /// <summary>
        /// Of those, the ones that passed.
        /// </summary>
        public int BaselinePassed { get; set; } = 0;

        /// <summary>
        /// The result in words, for example "6 of 8 (75%, 41 to 93) against 9 of 12 (75%, 47 to 91): no measurable change".
        /// </summary>
        public string? Summary { get; set; } = null;

        /// <summary>
        /// Person who started it, or null.
        /// </summary>
        public string? StartedByUserId { get; set; } = null;

        /// <summary>
        /// Manager that started it, or null.
        /// </summary>
        public string? StartedByEmployeeId { get; set; } = null;

        /// <summary>
        /// Root executive of the employee when it started (attribution).
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Lineage that asked for it, which its replays count against.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Person who stopped it, or null.
        /// </summary>
        public string? StoppedByUserId { get; set; } = null;

        /// <summary>
        /// Manager that stopped it, or null.
        /// </summary>
        public string? StoppedByEmployeeId { get; set; } = null;

        /// <summary>
        /// Why it was started or stopped.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// When it started (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it ended (UTC), or null.
        /// </summary>
        public DateTime? FinishedUtc { get; set; } = null;

        /// <summary>
        /// When it last changed (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
