namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What a fit check runs against: the tenant, the vessel, the dispatching executive, the slice targets set before
    /// dispatch and the employee a slice that names none goes to.
    /// </summary>
    internal sealed class PlanFitScope
    {
        internal string TenantId { get; set; } = Constants.DefaultTenantId;

        // A mission without a tenant is routed over every captain.
        internal bool AnyTenant { get; set; } = false;

        internal string? OwnerUserId { get; set; } = null;

        internal string? PlanId { get; set; } = null;

        internal Vessel? Vessel { get; set; } = null;

        internal string? ExecutiveId { get; set; } = null;

        internal Employee? DefaultEmployee { get; set; } = null;

        internal IReadOnlyDictionary<int, Employee> StageEmployees { get; set; } = new Dictionary<int, Employee>();

        internal Dictionary<int, PlanSlice> Overrides { get; set; } = new Dictionary<int, PlanSlice>();
    }
}
