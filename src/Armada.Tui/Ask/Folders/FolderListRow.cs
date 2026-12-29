namespace Armada.Tui.Ask.Folders
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// One row of the conversation list.
    /// </summary>
    public sealed class FolderListRow
    {
        /// <summary>
        /// What the row shows.
        /// </summary>
        public FolderListRowKindEnum Kind { get; }

        /// <summary>
        /// Identifies the row among the rows of one list. The id of a folder or a conversation.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Level: 1 at the top.
        /// </summary>
        public int Depth { get; }

        /// <summary>
        /// The folder of a folder row, or null.
        /// </summary>
        public ConversationFolder? Folder { get; init; } = null;

        /// <summary>
        /// Whether what is in the folder of a folder row is shown.
        /// </summary>
        public bool Expanded { get; init; } = false;

        /// <summary>
        /// The conversation of a conversation row, or null.
        /// </summary>
        public Conversation? Conversation { get; init; } = null;

        /// <summary>
        /// The folder the row is in, or null outside folders.
        /// </summary>
        public string? FolderId { get; init; } = null;

        /// <summary>
        /// The executive of a heading, or null for the heading of the conversations outside folders.
        /// </summary>
        public string? EmployeeId { get; init; } = null;

        /// <summary>
        /// Whether the cursor can stand on the row.
        /// </summary>
        public bool Selectable
        {
            get { return Kind == FolderListRowKindEnum.Folder || Kind == FolderListRowKindEnum.Conversation || Kind == FolderListRowKindEnum.More; }
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="kind">What the row shows.</param>
        /// <param name="key">Key.</param>
        /// <param name="depth">Level, 1 at the top.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> is null.</exception>
        public FolderListRow(FolderListRowKindEnum kind, string key, int depth)
        {
            Kind = kind;
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Depth = depth;
        }
    }
}
