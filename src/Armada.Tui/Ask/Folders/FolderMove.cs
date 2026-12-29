namespace Armada.Tui.Ask.Folders
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A move to ask the server for: of conversations, or of one folder.
    /// </summary>
    public sealed class FolderMove
    {
        /// <summary>
        /// The move of conversations, or null when a folder moves.
        /// </summary>
        public ConversationMoveRequest? Conversations { get; }

        /// <summary>
        /// The folder that moves, or null.
        /// </summary>
        public string? FolderId { get; }

        /// <summary>
        /// The new place of <see cref="FolderId"/>; both of its places are set, and empty means the top level or the end.
        /// </summary>
        public ConversationFolderUpdateRequest? Folder { get; }

        /// <summary>
        /// Move conversations.
        /// </summary>
        /// <param name="conversations">Request.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conversations"/> is null.</exception>
        public FolderMove(ConversationMoveRequest conversations)
        {
            Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
        }

        /// <summary>
        /// Move a folder.
        /// </summary>
        /// <param name="folderId">Folder.</param>
        /// <param name="parentFolderId">New parent, or null for the top level.</param>
        /// <param name="beforeFolderId">Folder it goes in front of, or empty for the last place.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="folderId"/> or <paramref name="beforeFolderId"/> is null.</exception>
        public FolderMove(string folderId, string? parentFolderId, string beforeFolderId)
        {
            FolderId = folderId ?? throw new ArgumentNullException(nameof(folderId));
            Folder = new ConversationFolderUpdateRequest { ParentFolderId = parentFolderId ?? "", BeforeFolderId = beforeFolderId ?? throw new ArgumentNullException(nameof(beforeFolderId)) };
        }
    }
}
