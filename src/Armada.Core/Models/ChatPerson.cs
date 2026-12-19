namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A chat account that a person linked to their Armada account (AG-16.4). What it may do is read from the Armada account on
    /// every message, so a change there works at once.
    /// </summary>
    public class ChatPerson
    {
        /// <summary>
        /// ID (chp_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ChatPersonIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The connection (chc_ prefix).
        /// </summary>
        public string ConnectionId { get; set; } = String.Empty;

        /// <summary>
        /// The account, by the provider's id.
        /// </summary>
        public string AccountId { get; set; } = String.Empty;

        /// <summary>
        /// The account's name, read again now and then. Null when the provider does not tell it: show the AccountId then.
        /// </summary>
        public string? AccountName { get; set; } = null;

        /// <summary>
        /// The Armada user.
        /// </summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>
        /// Its direct conversation with the app, by the provider's id, or null while none is known.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string? DirectChannelId { get; set; } = null;

        /// <summary>
        /// When it last wrote something Armada took (UTC).
        /// </summary>
        public DateTime? LastSeenUtc { get; set; } = null;

        /// <summary>
        /// When it was created (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
