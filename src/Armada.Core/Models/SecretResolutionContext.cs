namespace Armada.Core.Models
{
    /// <summary>
    /// For whom and where a secret is resolved (AG-8.2).
    /// </summary>
    public class SecretResolutionContext
    {
        /// <summary>
        /// Tenant of the work. A stored secret of another tenant is not found.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The run that will receive the value (a mission or a check run), or null when none will, as in a check. A lease is
        /// minted for one run and needs it.
        /// </summary>
        public string? RunId { get; set; } = null;
    }
}
