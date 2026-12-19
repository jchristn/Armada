namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What the answer covers for this caller.
    /// </summary>
    public class InsightScope
    {
        /// <summary>Kind.</summary>
        public InsightScopeKindEnum Kind { get; set; } = InsightScopeKindEnum.Tenant;

        /// <summary>The executives of the offices for Offices, the tops of the subtrees for Subtree. Empty for Tenant.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> EmployeeIds { get; set; } = new List<string>();

        /// <summary>Whether work that a person started with no executive is counted.</summary>
        public bool IncludesDirect { get; set; } = true;
    }
}
