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

        /// <summary>
        /// A card, shown in place of the text where the service can, or null.
        /// </summary>
        public ChatCard? Card { get; set; } = null;

        /// <summary>
        /// The post of the card, for its buttons.
        /// </summary>
        public string PostId { get; set; } = String.Empty;

        /// <summary>
        /// Version of the card, for its buttons.
        /// </summary>
        public int CardVersion { get; set; } = 0;
    }
}
