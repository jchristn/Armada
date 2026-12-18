namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Request body for creating a Harbor, harness or provisioning credential, or an enrollment code. The kind comes from the
    /// route and cannot be asked for.
    /// </summary>
    public class CredentialIssueRequest
    {
        /// <summary>
        /// Tenant of the owner. Read for a global administrator only; otherwise the caller's tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owner. Null is the caller. Only an administrator may name somebody else.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Name of the token.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Harbor the credential belongs to. Required for a Harbor credential. On an enrollment code it makes the code yield a
        /// Harbor credential instead of a personal token.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// When the credential, or the code, stops working. Null: a credential does not expire, a code works for a day.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;
    }
}
