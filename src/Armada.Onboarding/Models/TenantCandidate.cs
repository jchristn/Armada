namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A tenant an email may sign in to, and the Admiral it lives on.
    /// </summary>
    public class TenantCandidate
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string TenantName { get; set; } = "";

        /// <summary>
        /// Admiral id.
        /// </summary>
        public string AdmiralId { get; set; } = "";
    }
}
