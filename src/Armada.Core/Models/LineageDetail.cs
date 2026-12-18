namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A lineage with the totals of its root and the freeze that holds it.
    /// </summary>
    public class LineageDetail
    {
        /// <summary>
        /// The lineage.
        /// </summary>
        public Lineage Lineage { get; set; } = new Lineage();

        /// <summary>
        /// Counters of everything under its root.
        /// </summary>
        public LineageTotals RootTotals { get; set; } = new LineageTotals();

        /// <summary>
        /// The freeze that holds it, or null.
        /// </summary>
        public FreezeHold? Hold { get; set; } = null;

        /// <summary>
        /// Its newest missions, at most 100.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The newest ones, capped by LineageService")]
        public List<LineageMission> Missions { get; set; } = new List<LineageMission>();

        /// <summary>
        /// The newest lineages its runs opened, at most 100.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The newest ones, capped by LineageService")]
        public List<Lineage> Caused { get; set; } = new List<Lineage>();

        /// <summary>
        /// The newest guard trips in it, at most 25.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The newest ones, capped by LineageService")]
        public List<GuardEvent> GuardEvents { get; set; } = new List<GuardEvent>();
    }
}
