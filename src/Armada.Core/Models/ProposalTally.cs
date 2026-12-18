namespace Armada.Core.Models
{
    /// <summary>
    /// How often an employee's proposals for one tool were approved and denied.
    /// </summary>
    public sealed class ProposalTally
    {
        /// <summary>
        /// Approved.
        /// </summary>
        public long Approved { get; set; } = 0;

        /// <summary>
        /// Denied.
        /// </summary>
        public long Denied { get; set; } = 0;
    }
}
