namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments of the MCP tools that change or delete a folder of conversations.
    /// </summary>
    public class ConversationFolderToolArgs
    {
        /// <summary>
        /// Folder ID (cfl_ prefix).
        /// </summary>
        public string? FolderId { get; set; } = null;

        /// <summary>
        /// New name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Whether the folder is shown closed.
        /// </summary>
        public bool? Collapsed { get; set; } = null;

        /// <summary>
        /// Folder to move this one into; empty for the top level.
        /// </summary>
        public string? ParentFolderId { get; set; } = null;

        /// <summary>
        /// Folder to put this one in front of; empty for the last place.
        /// </summary>
        public string? BeforeFolderId { get; set; } = null;

        /// <summary>
        /// Whether a delete keeps what the folder holds.
        /// </summary>
        public bool? KeepConversations { get; set; } = null;
    }
}
