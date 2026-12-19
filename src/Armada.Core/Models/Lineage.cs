namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Everything that one event started: the root, the people it runs for, what caused it, its running counters and its state.
    /// </summary>
    public class Lineage
    {
        /// <summary>
        /// Lineage id (lin_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.LineageIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What was asked, in the words of its first mission without the stage in front, or null when no mission came of it.
        /// Read with a lineage and never stored.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What started it.
        /// </summary>
        public LineageRootKindEnum RootKind { get; set; } = LineageRootKindEnum.Person;

        /// <summary>
        /// Id of what started it, such as an objective or a schedule, or null.
        /// </summary>
        public string? RootReference { get; set; } = null;

        /// <summary>
        /// The executive it runs under, or null for a person's direct dispatch.
        /// </summary>
        public string? RootEmployeeId { get; set; } = null;

        /// <summary>
        /// The lineage at the top of the chain of causes, which is this one when a person or an outside event started it. Guards count on it and a freeze holds everything under it.
        /// </summary>
        public string RootLineageId { get; set; } = "";

        /// <summary>
        /// The lineage whose run opened this one, or null. The server sets it from the acting run.
        /// </summary>
        public string? CausedByLineageId { get; set; } = null;

        /// <summary>
        /// Hop of the run that opened it, where counting continues.
        /// </summary>
        public int OriginHop { get; set; } = 0;

        /// <summary>
        /// Depth of the run that opened it, where counting continues.
        /// </summary>
        public int OriginDepth { get; set; } = 0;

        /// <summary>
        /// Whether its work may start.
        /// </summary>
        public LineageStateEnum State { get; set; } = LineageStateEnum.Open;

        /// <summary>
        /// Turns so far.
        /// </summary>
        public long TurnCount { get; set; } = 0;

        /// <summary>
        /// Missions so far.
        /// </summary>
        public long MissionCount { get; set; } = 0;

        /// <summary>
        /// The highest hop of its work.
        /// </summary>
        public int HighestHop { get; set; } = 0;

        /// <summary>
        /// The greatest depth of its work.
        /// </summary>
        public int GreatestDepth { get; set; } = 0;

        /// <summary>
        /// When it was opened (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When work was last added (UTC).
        /// </summary>
        public DateTime LastActivityUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it closed (UTC), or null.
        /// </summary>
        public DateTime? ClosedUtc { get; set; } = null;

        /// <summary>
        /// The person who closed it, or null when it closed by itself.
        /// </summary>
        public string? ClosedByUserId { get; set; } = null;

        /// <summary>
        /// Trace context of the lineage's root span (W3C traceparent), or null while no one collected traces. The second part is the
        /// trace id to look up. Set by Armada.
        /// </summary>
        public string? TraceParent { get; set; } = null;

        /// <summary>
        /// The people it runs for.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<LineagePerson> People { get; set; } = new List<LineagePerson>();

        /// <summary>
        /// True for a person's dispatch that no executive handles.
        /// </summary>
        public bool Direct => RootKind == LineageRootKindEnum.Person && RootEmployeeId == null && CausedByLineageId == null;
    }
}
