namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Where a message of a conversation was written, when it was not in Armada.
    /// </summary>
    public class ChatMessageSource
    {
        /// <summary>
        /// Chat service.
        /// </summary>
        public ChatProviderEnum Provider { get; set; } = ChatProviderEnum.Slack;

        /// <summary>
        /// Connection (chc_ prefix).
        /// </summary>
        public string ConnectionId { get; set; } = String.Empty;

        /// <summary>
        /// Name of the connection.
        /// </summary>
        public string? ConnectionName { get; set; } = null;

        /// <summary>
        /// Link of the channel (chl_ prefix), or null when it was deleted.
        /// </summary>
        public string? LinkId { get; set; } = null;

        /// <summary>
        /// Name of the channel, or null when the service did not say or it was a direct message.
        /// </summary>
        public string? ChannelName { get; set; } = null;

        /// <summary>
        /// Whether it was a direct message to the app.
        /// </summary>
        public bool IsDirect { get; set; } = false;

        /// <summary>
        /// When the writer changed it in the chat, or null. Armada keeps the first text.
        /// </summary>
        public DateTime? EditedUtc { get; set; } = null;

        /// <summary>
        /// When the writer deleted it in the chat, or null. Armada keeps it.
        /// </summary>
        public DateTime? DeletedUtc { get; set; } = null;
    }
}
