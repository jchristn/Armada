namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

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

        /// <summary>
        /// People it calls by name, before its text.
        /// </summary>
        public List<ChatMention> Mentions { get; set; } = new List<ChatMention>();
    }
}
