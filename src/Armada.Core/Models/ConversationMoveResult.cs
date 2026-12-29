namespace Armada.Core.Models
{
    /// <summary>
    /// Answer of POST /api/v1/conversations/move.
    /// </summary>
    public class ConversationMoveResult
    {
        /// <summary>
        /// Folder the conversations are in now, or null when they are outside folders.
        /// </summary>
        public string? FolderId { get; set; } = null;

        /// <summary>
        /// Conversations that moved.
        /// </summary>
        public int Moved { get; set; } = 0;
    }
}
