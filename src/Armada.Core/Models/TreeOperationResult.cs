namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a move, retirement or restoration did.
    /// </summary>
    public class TreeOperationResult
    {
        /// <summary>
        /// The operation.
        /// </summary>
        public TreeOperationKindEnum Kind { get; set; } = TreeOperationKindEnum.Move;

        /// <summary>
        /// The employee after it.
        /// </summary>
        public Employee? Employee { get; set; } = null;

        /// <summary>
        /// Authority items revoked.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "Authority items the employee held")]
        public List<AuthorityChange> AuthorityRevoked { get; set; } = new List<AuthorityChange>();

        /// <summary>
        /// Direct reports that moved to the successor.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxDirectReports)]
        public List<string> ReportsMoved { get; set; } = new List<string>();

        /// <summary>
        /// Inbox items closed, each with a notice to its sender.
        /// </summary>
        public int InboxItemsClosed { get; set; } = 0;
    }
}
