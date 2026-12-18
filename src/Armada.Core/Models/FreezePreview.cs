namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What a freeze would do.
    /// </summary>
    public class FreezePreview
    {
        /// <summary>
        /// What it would hold.
        /// </summary>
        public FreezeScopeEnum Scope { get; set; } = FreezeScopeEnum.Tenant;

        /// <summary>
        /// Employee or lineage, or null.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// Tenant, or null for the server.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Whether it would stop the running work.
        /// </summary>
        public bool Cancel { get; set; } = false;

        /// <summary>
        /// The work it would hold, and the runs that it would stop with cancel.
        /// </summary>
        public FreezeWork Work { get; set; } = new FreezeWork();
    }
}
