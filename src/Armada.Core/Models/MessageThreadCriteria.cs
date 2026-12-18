namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of a thread page.
    /// </summary>
    public class MessageThreadCriteria
    {
        /// <summary>
        /// State.
        /// </summary>
        public MessageThreadStateEnum? State { get; set; } = null;

        /// <summary>
        /// An employee that takes part in it.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;
    }
}
