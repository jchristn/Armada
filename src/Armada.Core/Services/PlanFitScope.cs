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

        // Who could do a Build slice that names nobody, the one the Build stage has first; empty when that stage names no
        // employee of the organization, null when there is no such stage. Slices with another duty are resolved by it.
        internal List<Employee>? BuildEmployees { get; set; } = null;

        // A dispatch knows the employees of each slice, the resolved one first. Null for a plan.
        internal IReadOnlyDictionary<int, List<Employee>>? StageEmployees { get; set; } = null;

        internal Dictionary<int, PlanSlice> Overrides { get; set; } = new Dictionary<int, PlanSlice>();
    }
}
