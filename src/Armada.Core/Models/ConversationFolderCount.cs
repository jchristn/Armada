namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What lies directly in one folder of conversations.
    /// </summary>
    internal sealed class ConversationFolderCount
    {
        internal string FolderId { get; set; } = String.Empty;

        internal int Conversations { get; set; } = 0;

        internal int Unread { get; set; } = 0;

        internal int Archived { get; set; } = 0;

        internal int Pinned { get; set; } = 0;
    }
}
