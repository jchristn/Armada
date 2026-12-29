namespace Armada.Tui.Ask.Folders
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// What is moved: one folder, or conversations.
    /// </summary>
    public sealed class FolderDragItem
    {
        /// <summary>
        /// The folder, or null when conversations move.
        /// </summary>
        public string? FolderId { get; private init; } = null;

        /// <summary>
        /// The conversations, in the order they get.
        /// </summary>
        public IReadOnlyList<string> ConversationIds { get; private init; } = new List<string>();

        private FolderDragItem()
        {
        }

        /// <summary>
        /// A folder with everything in it.
        /// </summary>
        /// <param name="id">Folder id.</param>
        /// <returns>The item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        public static FolderDragItem OfFolder(string id)
        {
            return new FolderDragItem { FolderId = id ?? throw new ArgumentNullException(nameof(id)) };
        }

        /// <summary>
        /// Conversations.
        /// </summary>
        /// <param name="ids">Conversation ids.</param>
        /// <returns>The item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ids"/> is null.</exception>
        public static FolderDragItem OfConversations(params string[] ids)
        {
            ArgumentNullException.ThrowIfNull(ids);
            return new FolderDragItem { ConversationIds = ids.ToList() };
        }

        /// <summary>
        /// The folder or conversation of a row.
        /// </summary>
        /// <param name="row">Row, or null.</param>
        /// <returns>The item, or null for a row that cannot move.</returns>
        public static FolderDragItem? OfRow(FolderListRow? row)
        {
            if (row?.Folder != null) return OfFolder(row.Folder.Id);
            return row?.Conversation != null ? OfConversations(row.Conversation.Id) : null;
        }
    }
}
