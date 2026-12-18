namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The guards that apply to an employee, a lineage or the tenant.
    /// </summary>
    public class GuardsInForce
    {
        /// <summary>
        /// The employee asked about, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The lineage asked about, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The guards, or the one asked for.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One row for each guard")]
        public List<GuardExplanation> Guards { get; set; } = new List<GuardExplanation>();
    }
}
