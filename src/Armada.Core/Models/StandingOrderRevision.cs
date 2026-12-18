namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One change of a standing order, with its origin (AG-5.5). Child row of its order, keyed by the order and its number.
    /// </summary>
    public class StandingOrderRevision
    {
        #region Public-Members

        /// <summary>
        /// The order.
        /// </summary>
        public string StandingOrderId { get; set; } = String.Empty;

        /// <summary>
        /// Number, from 1.
        /// </summary>
        public int Number { get; set; } = 1;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = Constants.DefaultTenantId;

        /// <summary>
        /// Who made the change.
        /// </summary>
        public StandingOrderOriginEnum Origin { get; set; } = StandingOrderOriginEnum.Person;

        /// <summary>
        /// The person who made it, or on whose request an employee made it.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The employee that made it, when one did.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// What changed, in words: created, paused, resumed, or the fields that changed.
        /// </summary>
        public string Change { get; set; } = String.Empty;

        /// <summary>
        /// The reason given, if any.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The state after the change.
        /// </summary>
        public StandingOrderStateEnum State { get; set; } = StandingOrderStateEnum.Draft;

        /// <summary>
        /// The definition after the change.
        /// </summary>
        public StandingOrderDefinition Definition { get; set; } = new StandingOrderDefinition();

        /// <summary>
        /// When.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
