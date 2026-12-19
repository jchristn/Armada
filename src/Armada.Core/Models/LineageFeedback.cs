namespace Armada.Core.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// The findings, disputes and escalations of some lineages, as the retrospective reads them.
    /// </summary>
    public class LineageFeedback
    {
        /// <summary>
        /// Whether this Admiral records them.
        /// </summary>
        public bool Recorded { get; set; } = true;

        /// <summary>
        /// The findings.
        /// </summary>
        internal List<FindingOutcome> Findings { get; set; } = new List<FindingOutcome>();

        /// <summary>
        /// How many disputes there were.
        /// </summary>
        public long Disputes { get; set; } = 0;

        /// <summary>
        /// How many escalations there were.
        /// </summary>
        public long Escalations { get; set; } = 0;
    }
}
