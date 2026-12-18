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
        /// The person who was shown the value.
        /// </summary>
        public string RevealedByUserId { get; set; } = "";

        /// <summary>
        /// What was revealed, for example <c>credential</c>.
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
        /// The reason the person gave.
        /// </summary>
        public string Reason { get; set; } = "";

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
