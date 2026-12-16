namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// Tenant creation with an owner (POST /api/v1/tenants, 1.8.0).
    /// </summary>
    public class AdmiralTenantCreateRequest
    {
        /// <summary>
        /// Tenant name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Owner.
        /// </summary>
        public AdmiralOwnerRequest? Owner { get; set; } = null;

        /// <summary>
        /// Create a credential for the owner.
        /// </summary>
        public bool CreateCredential { get; set; } = false;

        /// <summary>
        /// Credential name.
        /// </summary>
        public string? CredentialName { get; set; } = null;
    }
}
