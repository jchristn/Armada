namespace Armada.Core.Services.Chat
{
    using System;

    /// <summary>
    /// A message for a chat.
    /// </summary>
    public sealed class ChatOutgoing
    {
        /// <summary>
        /// The channel.
        /// </summary>
        public string ChannelId { get; set; } = String.Empty;

        /// <summary>
        /// The thread, or null.
        /// </summary>
        public string? ThreadId { get; set; } = null;

        /// <summary>
        /// The text, in Markdown.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// The employee who says it, or null for Armada itself.
        /// </summary>
        public string? AuthorName { get; set; } = null;
    }
}
