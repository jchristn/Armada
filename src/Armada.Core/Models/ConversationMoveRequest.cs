namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/conversations/move. All of the conversations move, or none.
    /// </summary>
    public class ConversationMoveRequest
    {
        /// <summary>
        /// Conversations (ath_ prefix) to move, in the order they get. At most 1000.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> ConversationIds { get; set; } = new List<string>();

        /// <summary>
        /// Folder (cfl_ prefix) to put them in; null or empty takes them out of their folder. The field must be present.
        /// </summary>
        public string? FolderId
        {
            get => _FolderId;
            set
            {
                _FolderId = value;
                FolderIdSpecified = true;
            }
        }

        /// <summary>
        /// Conversation in the folder to put them in front of. Null for the top of the folder, empty for the end.
        /// </summary>
        public string? BeforeConversationId { get; set; } = null;

        /// <summary>
        /// Whether the request named FolderId, also with null.
        /// </summary>
        [JsonIgnore]
        public bool FolderIdSpecified { get; private set; } = false;

        private string? _FolderId = null;
    }
}
