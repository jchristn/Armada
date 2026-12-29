namespace Armada.Tui.Ask.Folders
{
    using System;

    /// <summary>
    /// A place something can be dropped on.
    /// </summary>
    public sealed class FolderDropTarget
    {
        /// <summary>
        /// Kind of place.
        /// </summary>
        public FolderDropTargetKindEnum Kind { get; }

        /// <summary>
        /// The folder of the place. For <see cref="FolderDropTargetKindEnum.LastFolder"/> the parent, null at the top level.
        /// </summary>
        public string? FolderId { get; }

        /// <summary>
        /// The conversation of <see cref="FolderDropTargetKindEnum.BeforeConversation"/>, or null.
        /// </summary>
        public string? ConversationId { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="kind">Kind of place.</param>
        /// <param name="folderId">Folder, or null.</param>
        /// <param name="conversationId">Conversation, or null.</param>
        public FolderDropTarget(FolderDropTargetKindEnum kind, string? folderId = null, string? conversationId = null)
        {
            Kind = kind;
            FolderId = folderId;
            ConversationId = conversationId;
        }

        /// <summary>
        /// What dropping on a row of the terminal list means: a folder takes it in, a conversation in a folder gets it in front,
        /// and anything outside folders takes it out.
        /// </summary>
        /// <param name="row">Row, or null for the empty space below the list.</param>
        /// <returns>The place.</returns>
        /// <exception cref="ArgumentException">Thrown for the heading of an executive, which takes nothing.</exception>
        public static FolderDropTarget OfRow(FolderListRow? row)
        {
            if (row?.Kind == FolderListRowKindEnum.Heading && row.EmployeeId != null) throw new ArgumentException("The heading of an executive takes nothing.", nameof(row));
            if (row?.Folder != null) return new FolderDropTarget(FolderDropTargetKindEnum.Into, row.Folder.Id);
            if (String.IsNullOrEmpty(row?.FolderId)) return new FolderDropTarget(FolderDropTargetKindEnum.Unfiled);
            if (row.Conversation != null) return new FolderDropTarget(FolderDropTargetKindEnum.BeforeConversation, row.FolderId, row.Conversation.Id);
            return new FolderDropTarget(row.Kind == FolderListRowKindEnum.More ? FolderDropTargetKindEnum.EndOfFolder : FolderDropTargetKindEnum.Into, row.FolderId);
        }
    }
}
