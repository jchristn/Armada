namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the list of wakes.
    /// </summary>
    public class WakeCriteria
    {
        /// <summary>
        /// Only wakes in this state.
        /// </summary>
        public WakeStateEnum? State { get; set; } = null;

        /// <summary>
        /// Only wakes with this outcome.
        /// </summary>
        public WakeOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// Only wakes from this source.
        /// </summary>
        public WakeSourceEnum? Source { get; set; } = null;

        /// <summary>
        /// Only wakes of this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only wakes of this standing order.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// Only wakes in this lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;
    }
}
