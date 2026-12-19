namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A one-time code that links a chat account. Only its hash is stored.
    /// </summary>
    public class ChatLinkCode
    {
        /// <summary>
        /// ID (chn_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ChatLinkCodeIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The connection it works on.
        /// </summary>
        public string ConnectionId { get; set; } = String.Empty;

        /// <summary>
        /// The signed-in person who made it.
        /// </summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>
        /// SHA-256 of the code.
        /// </summary>
        public string CodeHash { get; set; } = String.Empty;

        /// <summary>
        /// Until when it works (UTC).
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was created (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
