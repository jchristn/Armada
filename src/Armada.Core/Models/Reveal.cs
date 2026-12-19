namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The record that a person was shown a stored secret. It never holds the secret.
    /// </summary>
    public class Reveal
    {
        /// <summary>
        /// Event raised when a credential was revealed.
        /// </summary>
        public const string EventType = "credential.revealed";

        /// <summary>
        /// Unique identifier (prefix: rvl_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.RevealIdPrefix, 24);

        /// <summary>
        /// Tenant that owns what was revealed.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The person who was shown the value, or the owner of the personal token that asked for it.
        /// </summary>
        public string RevealedByUserId { get; set; } = "";

        /// <summary>
        /// Subject kind of a credential.
        /// </summary>
        public const string CredentialKind = "credential";

        /// <summary>
        /// Subject kind of a secret in the vault.
        /// </summary>
        public const string SecretKind = "secret";

        /// <summary>
        /// What was revealed: <c>credential</c> or <c>secret</c>.
        /// </summary>
        public string SubjectKind { get; set; } = "credential";

        /// <summary>
        /// Id of what was revealed.
        /// </summary>
        public string SubjectId { get; set; } = "";

        /// <summary>
        /// The person it belongs to, or null.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// The reason the person gave. Empty when a personal token asked, which gives none.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// The personal token that asked for the value through its reveal scope, or null when a person did.
        /// </summary>
        public string? TokenId { get; set; } = null;

        /// <summary>
        /// The admin who scoped that token to the secret, or null when a person asked.
        /// </summary>
        public string? ScopedByUserId { get; set; } = null;

        /// <summary>
        /// The Harbor that showed the value to a person at that computer (hbr_), or null when the Admiral revealed it.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// The client the call came from, or null when it did not say.
        /// </summary>
        public string? Client { get; set; } = null;

        /// <summary>
        /// The address the call came from, or null when it is not known.
        /// </summary>
        public string? Address { get; set; } = null;

        /// <summary>
        /// When, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
