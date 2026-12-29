namespace Armada.Tui.Ask.Folders
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What has been read of the conversations of one folder, or of those outside folders. Not changed after it is built.
    /// </summary>
    public sealed class ConversationPart
    {
        /// <summary>
        /// The conversations, in the order they are shown.
        /// </summary>
        public IReadOnlyList<Conversation> Items { get; }

        /// <summary>
        /// Whether the server has more than <see cref="Items"/>.
        /// </summary>
        public bool More { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="items">Conversations, or null for none.</param>
        /// <param name="more">Whether the server has more.</param>
        public ConversationPart(IReadOnlyList<Conversation>? items = null, bool more = false)
        {
            Items = items ?? new List<Conversation>();
            More = more;
        }
    }
}
