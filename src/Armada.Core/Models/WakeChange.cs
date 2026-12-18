namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What the wake.changed event says: a wake was claimed, started or ended, or a standing order changed.
    /// </summary>
    public class WakeChange
    {
        /// <summary>
        /// The event type.
        /// </summary>
        public const string EventType = "wake.changed";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = Constants.DefaultTenantId;

        /// <summary>
        /// The wake, or null when only the order changed.
        /// </summary>
        public string? WakeId { get; set; } = null;

        /// <summary>
        /// The order.
        /// </summary>
        public string StandingOrderId { get; set; } = "";

        /// <summary>
        /// The employee.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The wake's state, or null.
        /// </summary>
        public WakeStateEnum? State { get; set; } = null;

        /// <summary>
        /// The wake's outcome, or null.
        /// </summary>
        public WakeOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// The order's state.
        /// </summary>
        public StandingOrderStateEnum OrderState { get; set; } = StandingOrderStateEnum.Active;
    }
}
