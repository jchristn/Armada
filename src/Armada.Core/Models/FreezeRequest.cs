namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What to freeze.
    /// </summary>
    public class FreezeRequest
    {
        /// <summary>
        /// What to hold.
        /// </summary>
        public FreezeScopeEnum Scope { get; set; } = FreezeScopeEnum.Tenant;

        /// <summary>
        /// Employee id for Employee and Subtree, lineage id for Lineage. Left out for Tenant and Server.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// Tenant to freeze. Only a global admin may send one, and only with Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Why. Required to place a freeze, not to preview one.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Whether to cancel the work that runs. Its progress is kept the way a recall keeps it. Otherwise it finishes and its landing waits.
        /// </summary>
        public bool Cancel { get; set; } = false;
    }
}
