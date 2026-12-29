namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Answer of DELETE /api/v1/conversation-folders/{id}. One request deletes at most 1000 conversations: send it again until
    /// Complete is true, or until it deletes nothing more.
    /// </summary>
    public class ConversationFolderDeleteResult
    {
        /// <summary>
        /// Whether the folder is gone.
        /// </summary>
        public bool Complete { get; set; } = false;

        /// <summary>
        /// Folders this request deleted.
        /// </summary>
        public int DeletedFolders { get; set; } = 0;

        /// <summary>
        /// Conversations this request deleted. 0 when they were kept.
        /// </summary>
        public int DeletedConversations { get; set; } = 0;

        /// <summary>
        /// Conversations that are still in the folder and below it, archived ones included.
        /// </summary>
        public int RemainingConversations { get; set; } = 0;

        /// <summary>
        /// Conversations that could not be deleted, with the reason.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems, Reason = "One request tries at most MaxRequestItems conversations.")]
        public List<DeleteMultipleSkipped> Skipped { get; set; } = new List<DeleteMultipleSkipped>();
    }
}
