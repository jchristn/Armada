namespace Armada.Core.Models
{

    /// <summary>
    /// How many findings an employee raised, and how many of them turned out right. Upheld over Raised is the precision of a reviewer.
    /// </summary>
    public class FindingTally
    {
        /// <summary>
        /// Findings raised.
        /// </summary>
        public long Raised { get; set; } = 0;

        /// <summary>
        /// Raised findings that were upheld.
        /// </summary>
        public long Upheld { get; set; } = 0;

        /// <summary>
        /// Raised findings that were settled the other way.
        /// </summary>
        public long NotUpheld { get; set; } = 0;

        /// <summary>
        /// Raised findings nobody has settled yet.
        /// </summary>
        public long Unsettled { get; set; } = 0;
    }
}
