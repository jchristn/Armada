namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a move would do: where the employee goes, how many move with it and which authority they would lose. Authority
    /// is recomputed against the new chain of managers, so it can shrink and never grow.
    /// </summary>
    public class MovePreview
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Employee name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Manager now.
        /// </summary>
        public string? FromManagerId { get; set; } = null;

        /// <summary>
        /// Its name.
        /// </summary>
        public string? FromManagerName { get; set; } = null;

        /// <summary>
        /// Manager after the move, or null for a root.
        /// </summary>
        public string? ToManagerId { get; set; } = null;

        /// <summary>
        /// Its name.
        /// </summary>
        public string? ToManagerName { get; set; } = null;

        /// <summary>
        /// Employees that move: the employee and everyone below it.
        /// </summary>
        public int Moving { get; set; } = 0;

        /// <summary>
        /// Authority items that would be revoked.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "Authority items held in the subtree that moves")]
        public List<AuthorityChange> AuthorityLost { get; set; } = new List<AuthorityChange>();

        /// <summary>
        /// Why it would be refused. Empty when it is allowed.
        /// </summary>
        [CollectionBound(16, Reason = "One per rule a move breaks")]
        public List<OrganizationRefusal> Refusals { get; set; } = new List<OrganizationRefusal>();
    }
}
