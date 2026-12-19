namespace Armada.Core.Models
{
    /// <summary>
    /// The findings of a lineage by what became of them.
    /// </summary>
    public class RetrospectiveFindings
    {
        /// <summary>
        /// Whether this Admiral records findings. When false, the zeros say nothing.
        /// </summary>
        public bool Recorded { get; set; } = false;

        /// <summary>
        /// All findings.
        /// </summary>
        public long Total { get; set; } = 0;

        /// <summary>
        /// Fixed by the employee they were addressed to.
        /// </summary>
        public long Fixed { get; set; } = 0;

        /// <summary>
        /// Rejected with a reason.
        /// </summary>
        public long Rejected { get; set; } = 0;

        /// <summary>
        /// Put on the backlog.
        /// </summary>
        public long Deferred { get; set; } = 0;

        /// <summary>
        /// Marked as a copy of another finding.
        /// </summary>
        public long Duplicate { get; set; } = 0;

        /// <summary>
        /// Left without an answer.
        /// </summary>
        public long Open { get; set; } = 0;

        /// <summary>
        /// Fixed, deferred, or decided for their author in a dispute.
        /// </summary>
        public long Upheld { get; set; } = 0;
    }
}
