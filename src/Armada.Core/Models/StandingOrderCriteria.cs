namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the list of standing orders.
    /// </summary>
    public class StandingOrderCriteria
    {
        /// <summary>
        /// Only orders in this state.
        /// </summary>
        public StandingOrderStateEnum? State { get; set; } = null;

        /// <summary>
        /// Only orders of this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only orders with this action.
        /// </summary>
        public StandingOrderActionEnum? Action { get; set; } = null;

        /// <summary>
        /// Only orders that a wake holds until a person answers.
        /// </summary>
        public bool HeldOnly { get; set; } = false;
    }
}
