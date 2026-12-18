namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The counters of every lineage under one root, added up.
    /// </summary>
    public class LineageTotals
    {
        /// <summary>
        /// Lineages under the root.
        /// </summary>
        public int Lineages { get; set; } = 0;

        /// <summary>
        /// Turns.
        /// </summary>
        public long Turns { get; set; } = 0;

        /// <summary>
        /// Missions.
        /// </summary>
        public long Missions { get; set; } = 0;

        /// <summary>
        /// The highest hop.
        /// </summary>
        public int HighestHop { get; set; } = 0;

        /// <summary>
        /// The greatest depth.
        /// </summary>
        public int GreatestDepth { get; set; } = 0;

        /// <summary>
        /// Turns and missions together, which the work ceiling counts.
        /// </summary>
        public long Work => Turns + Missions;
    }
}
