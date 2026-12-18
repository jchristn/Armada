namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Where a piece of work stands in a lineage.
    /// </summary>
    public class LineagePosition
    {
        /// <summary>
        /// Lineage id (lin_).
        /// </summary>
        public string LineageId { get; set; } = "";

        /// <summary>
        /// Hand-offs from the root: 1 more than the highest hop among the things handed to the run.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// Delegations from the root: how many runs of employees stand between the work and what started the lineage.
        /// </summary>
        public int Depth { get; set; } = 0;
    }
}
