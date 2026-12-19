namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// A lineage to open.
    /// </summary>
    public class LineageOpening
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What starts it.
        /// </summary>
        public LineageRootKindEnum RootKind { get; set; } = LineageRootKindEnum.Person;

        /// <summary>
        /// Id of what starts it, or null.
        /// </summary>
        public string? RootReference { get; set; } = null;

        /// <summary>
        /// The executive it runs under, or null for a direct dispatch.
        /// </summary>
        public string? RootEmployeeId { get; set; } = null;

        /// <summary>
        /// The people it runs for.
        /// </summary>
        public List<string> UserIds { get; set; } = new List<string>();

        /// <summary>
        /// Where the run that opens it stands, or null when no run does. Take it from
        /// <see cref="Armada.Core.Services.LineageContext.PositionOfAsync"/>, never from a request.
        /// </summary>
        public LineagePosition? Cause { get; set; } = null;

        /// <summary>
        /// Trace context that came with the signed request which starts it (W3C traceparent), or null.
        /// </summary>
        public string? CallerTraceParent { get; set; } = null;

        /// <summary>
        /// Trace contexts of the work it carries on, such as the missions a release ships. When they are all of one trace, the
        /// lineage stays in that trace; otherwise it has one of its own with a link to each. Counts for tracing only.
        /// </summary>
        public List<string> WorkTraceParents { get; set; } = new List<string>();
    }
}
