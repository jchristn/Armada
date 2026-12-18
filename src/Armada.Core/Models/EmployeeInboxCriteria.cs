namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of an employee's inbox.
    /// </summary>
    public class EmployeeInboxCriteria
    {
        /// <summary>
        /// Only items that are Pending or Delivered.
        /// </summary>
        public bool OpenOnly { get; set; } = false;

        /// <summary>
        /// Only items in this state, or null for any.
        /// </summary>
        public InboxItemStateEnum? State { get; set; } = null;

        /// <summary>
        /// Only items of this kind, or null for any.
        /// </summary>
        public InboxItemKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Only items of this urgency, or null for any.
        /// </summary>
        public InboxUrgencyEnum? Urgency { get; set; } = null;
    }
}
