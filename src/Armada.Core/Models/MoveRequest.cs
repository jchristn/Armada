namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Move an employee under another manager, or make it a root. A person may move any employee; a manager may move one
    /// within its own subtree.
    /// </summary>
    public class MoveRequest
    {
        /// <summary>
        /// New manager, or null to make the employee a root.
        /// </summary>
        public string? ManagerId { get; set; } = null;

        /// <summary>
        /// Person a root answers to. A person's act.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
