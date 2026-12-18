namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the lineage list.
    /// </summary>
    public class LineageCriteria
    {
        /// <summary>
        /// Lineages in this state.
        /// </summary>
        public LineageStateEnum? State { get; set; } = null;

        /// <summary>
        /// Lineages started by this kind of event.
        /// </summary>
        public LineageRootKindEnum? RootKind { get; set; } = null;

        /// <summary>
        /// Lineages started by this thing.
        /// </summary>
        public string? RootReference { get; set; } = null;

        /// <summary>
        /// Lineages of this executive.
        /// </summary>
        public string? RootEmployeeId { get; set; } = null;

        /// <summary>
        /// Lineages under this root.
        /// </summary>
        public string? RootLineageId { get; set; } = null;

        /// <summary>
        /// Lineages opened by the runs of this one.
        /// </summary>
        public string? CausedByLineageId { get; set; } = null;
    }
}
