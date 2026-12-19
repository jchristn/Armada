namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One thread of a chat and what Armada knows it as (AG-16.5): for an office, the conversation it is.
    /// </summary>
    public class ChatThread
    {
        /// <summary>
        /// ID (cht_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ChatThreadIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The connection.
        /// </summary>
        public string ConnectionId { get; set; } = String.Empty;

        /// <summary>
        /// The channel link it belongs to.
        /// </summary>
        public string LinkId { get; set; } = String.Empty;

        /// <summary>
        /// The channel, by the provider's id.
        /// </summary>
        public string ChannelId { get; set; } = String.Empty;

        /// <summary>
        /// The first message of the thread, by the provider's id. "direct" for a direct message outside a thread.
        /// </summary>
        public string ThreadId { get; set; } = String.Empty;

        /// <summary>
        /// The conversation, for an office.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The lineage, for a piece of work.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// When it was created (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The id of a post's thread at the provider, or null when it is not in one.
        /// </summary>
        /// <returns>The id, or null.</returns>
        public string? ReplyThreadId()
        {
            return String.Equals(ThreadId, ChatLink.Direct, StringComparison.Ordinal) ? null : ThreadId;
        }
    }
}
