namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of a message page.
    /// </summary>
    public class AgentMessageCriteria
    {
        /// <summary>
        /// Thread.
        /// </summary>
        public string? MessageThreadId { get; set; } = null;

        /// <summary>
        /// The employee that sent or got it.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Urgency.
        /// </summary>
        public InboxUrgencyEnum? Urgency { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;
    }
}
