namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// TenantCreateResult (1.8.0): tenant fields plus owner and credential.
    /// </summary>
    public class AdmiralTenantCreateResult : AdmiralTenant
    {
        /// <summary>
        /// Owner user id.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Owner email.
        /// </summary>
        public string? OwnerEmail { get; set; } = null;

        /// <summary>
        /// Credential, when requested.
        /// </summary>
        public AdmiralCredentialSummary? Credential { get; set; } = null;
    }
}
