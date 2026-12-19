namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A key that signs a tenant's Agent Cards (AG-4.6). Only the public half is ever served.
    /// </summary>
    public class A2ASigningKey
    {
        #region Public-Members

        /// <summary>
        /// Key id (csk_), also the kid of its signatures.
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.A2ASigningKeyIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Signature algorithm, ES256.
        /// </summary>
        public string Algorithm { get; set; } = "ES256";

        /// <summary>
        /// The public key as a JSON Web Key.
        /// </summary>
        public string PublicJwk { get; set; } = String.Empty;

        /// <summary>
        /// The vault secret (sec_) that holds the private key.
        /// </summary>
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public A2ASigningKeyStateEnum State { get; set; } = A2ASigningKeyStateEnum.Active;

        /// <summary>
        /// Who rotated it in, or null for the key made when the first card was served.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// When it was made.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When a rotation replaced it, or null.
        /// </summary>
        public DateTime? RetiredUtc { get; set; } = null;

        /// <summary>
        /// Until when a replaced key is still published, or null.
        /// </summary>
        public DateTime? ValidUntilUtc { get; set; } = null;

        #endregion
    }
}
