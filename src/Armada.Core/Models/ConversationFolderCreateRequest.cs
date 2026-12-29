namespace Armada.Core.Models
{
    /// <summary>
    /// Body of POST /api/v1/conversation-folders.
    /// </summary>
    public class ConversationFolderCreateRequest
    {
        /// <summary>
        /// Name of the folder, 1 to 100 characters after trimming.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Executive (emp_ prefix) whose conversations the folder is for, or null for the executive of the parent folder, or
        /// for the built-in executive at the top level.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Folder (cfl_ prefix) to put the new one in, or null for the top level.
        /// </summary>
        public string? ParentFolderId { get; set; } = null;
    }
}
