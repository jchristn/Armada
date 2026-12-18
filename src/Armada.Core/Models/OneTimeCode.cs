namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// A code that is exchanged once for a credential. Only its hash is stored.
    /// </summary>
    public class OneTimeCode
    {
        /// <summary>
        /// Unique identifier (prefix: otc_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.OneTimeCodeIdPrefix, 24);

        /// <summary>
        /// Tenant of the user.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The user the credential will belong to.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// What the code is exchanged for.
        /// </summary>
        public OneTimeCodeKindEnum Kind { get; set; } = OneTimeCodeKindEnum.Enrollment;

        /// <summary>
        /// Kind of credential the code yields.
        /// </summary>
        public CredentialKindEnum CredentialKind { get; set; } = CredentialKindEnum.Personal;

        /// <summary>
        /// Scope of the credential: the Harbor id of a Harbor credential, otherwise null.
        /// </summary>
        public string? Scope { get; set; } = null;

        /// <summary>
        /// Name the credential gets when the caller gives none.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// The code. Present only in the answer that creates it.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// Hash of the code. Never serialized.
        /// </summary>
        [JsonIgnore]
        public string CodeHash { get; set; } = "";

        /// <summary>
        /// User who created the code, or null when the Admiral did.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// When the code stops working, in UTC, or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// When the code was used, in UTC, or null.
        /// </summary>
        public DateTime? UsedUtc { get; set; } = null;

        /// <summary>
        /// Creation time in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
