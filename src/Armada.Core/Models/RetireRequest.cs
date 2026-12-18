namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Retire an employee.
    /// </summary>
    public class RetireRequest
    {
        /// <summary>
        /// Employee that takes over the direct reports; by default the retiring employee's manager.
        /// </summary>
        public string? SuccessorId { get; set; } = null;

        /// <summary>
        /// Why. Sent to those whose inbox items are closed.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
