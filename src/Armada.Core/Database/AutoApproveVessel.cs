namespace Armada.Core.Database
{
    /// <summary>
    /// A vessel whose auto-approve switch was set, and the rule it becomes.
    /// </summary>
    internal sealed class AutoApproveVessel
    {
        /// <summary>
        /// Vessel.
        /// </summary>
        internal string VesselId { get; init; } = "";

        /// <summary>
        /// Tenant, or null.
        /// </summary>
        internal string? TenantId { get; init; } = null;

        /// <summary>
        /// True for an Allow rule, false for a Deny rule.
        /// </summary>
        internal bool Allow { get; init; } = false;
    }
}
