namespace Armada.Core.Models
{
    /// <summary>
    /// Body of PUT /api/v1/conversation-folders/{id}. A field that is null or absent leaves its value as it is.
    /// </summary>
    public class ConversationFolderUpdateRequest
    {
        /// <summary>
        /// New name, 1 to 100 characters after trimming.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Whether the folder is shown closed.
        /// </summary>
        public bool? Collapsed { get; set; } = null;

        /// <summary>
        /// Folder (cfl_ prefix) to move this one into. Empty for the top level. Without BeforeFolderId a folder that gets a new
        /// parent goes to the top there.
        /// </summary>
        public string? ParentFolderId { get; set; } = null;

        /// <summary>
        /// Folder (cfl_ prefix) to put this one in front of, which must have the same parent as the result. Empty for the last
        /// place.
        /// </summary>
        public string? BeforeFolderId { get; set; } = null;
    }
}
