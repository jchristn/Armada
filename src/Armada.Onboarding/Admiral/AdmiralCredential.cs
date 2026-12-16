namespace Armada.Onboarding.Admiral
{
    using System;

    /// <summary>
    /// A credential as the Admiral returns it.
    /// </summary>
    public class AdmiralCredential
    {
        /// <summary>
        /// Credential id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// User id.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Bearer token (only in the create response).
        /// </summary>
        public string? BearerToken { get; set; } = null;

        /// <summary>
        /// Active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
