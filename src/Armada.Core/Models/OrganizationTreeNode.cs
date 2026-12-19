namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One employee in an organization tree, with the employees below it.
    /// </summary>
    public class OrganizationTreeNode
    {
        /// <summary>
        /// The employee.
        /// </summary>
        public Employee Employee { get; set; }

        /// <summary>
        /// Levels below the top of the tree this node was returned in. The top is 0.
        /// </summary>
        public int Depth { get; set; } = 0;

        /// <summary>
        /// Health on the org chart: the worst of its latest report and what Armada measured. Unknown where a tree is read
        /// without it.
        /// </summary>
        public ReportHealthEnum Health { get; set; } = ReportHealthEnum.Unknown;

        /// <summary>
        /// Why the health is what it is, in plain words. Empty when nothing is wrong and no recent report says otherwise.
        /// </summary>
        [CollectionBound(8, Reason = "One per cause of a health")]
        public List<string> HealthReasons { get; set; } = new List<string>();

        /// <summary>
        /// When it wakes by itself next and why, or that nothing wakes it. Null where a tree is read without it.
        /// </summary>
        public NextWake? NextWake { get; set; } = null;

        /// <summary>
        /// Direct reports, by name.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxDirectReports, Reason = "Refused at the hire or move that would exceed it; a read that includes retired employees is rejected above it")]
        public List<OrganizationTreeNode> Reports { get; set; } = new List<OrganizationTreeNode>();

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="depth">Levels below the top.</param>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public OrganizationTreeNode(Employee employee, int depth = 0)
        {
            Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            Depth = depth;
        }
    }
}
