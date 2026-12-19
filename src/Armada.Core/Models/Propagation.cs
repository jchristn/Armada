namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The update work that one release opened in the repositories that depend on it (AG-8.16, docs/PUBLISHING.md). Every update is a lineage caused by the release, so all of it counts on one root. A propagation updates and never releases: a dependent's own release needs its own approval.
    /// </summary>
    public class Propagation
    {
        /// <summary>
        /// Unique identifier (prefix: pgn_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.PropagationIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The release.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// The vessel that was released.
        /// </summary>
        public string SourceVesselId { get; set; } = "";

        /// <summary>
        /// Its name when the propagation opened.
        /// </summary>
        public string SourceVesselName { get; set; } = "";

        /// <summary>
        /// The version that was released.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// The packages that were published.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "PropagationService refuses more")]
        public List<string> Packages { get; set; } = new List<string>();

        /// <summary>
        /// Where it stands.
        /// </summary>
        public PropagationStateEnum State { get; set; } = PropagationStateEnum.Open;

        /// <summary>
        /// What it waits for, or how it ended, in a sentence.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// The lineage of the release. Every update records it as its cause.
        /// </summary>
        public string CauseLineageId { get; set; } = "";

        /// <summary>
        /// The root everything is counted on.
        /// </summary>
        public string RootLineageId { get; set; } = "";

        /// <summary>
        /// Agent-to-agent hands between the root and the updates.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// Delegations between the root and the updates.
        /// </summary>
        public int Depth { get; set; } = 0;

        /// <summary>
        /// Most updates in one batch: the fan-out width when it opened.
        /// </summary>
        public int BatchWidth { get; set; } = 1;

        /// <summary>
        /// The employee that released, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// That employee's revision at the time.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// The root of that employee's tree at the time.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// The person it runs for, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Repositories in it.
        /// </summary>
        public int TargetCount { get; set; } = 0;

        /// <summary>
        /// Repositories left for a person.
        /// </summary>
        public int LeftForPersonCount { get; set; } = 0;

        /// <summary>
        /// The repositories in order. Filled when one propagation is read, and empty in a list.
        /// </summary>
        [CollectionBound(PropagationLimits.MaxTargets, Reason = "PropagationService refuses more")]
        public List<PropagationTarget> Targets { get; set; } = new List<PropagationTarget>();

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it finished, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;
    }
}
