namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A folder in which one person keeps conversations with one executive. Nobody else sees it, also when a conversation in it
    /// is shared.
    /// </summary>
    public class ConversationFolder
    {
        /// <summary>
        /// Most characters in a name.
        /// </summary>
        public const int MaxNameLength = 100;

        /// <summary>
        /// Most levels of folders, the top one included.
        /// </summary>
        public const int MaxDepth = 5;

        /// <summary>
        /// Most folders of one person with one executive.
        /// </summary>
        public const int MaxFolders = 200;

        /// <summary>
        /// Most conversations directly in one folder, archived ones included.
        /// </summary>
        public const int MaxConversations = 1000;

        /// <summary>
        /// Folder identifier (cfl_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Tenant of the owner.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Person the folder belongs to (usr_ prefix).
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Executive whose conversations the folder holds (emp_ prefix).
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Folder this one is in (cfl_ prefix), or null at the top level.
        /// </summary>
        public string? ParentFolderId { get; set; } = null;

        /// <summary>
        /// Name, trimmed, 1 to 100 characters. Two folders may have the same one.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// Order among the folders with the same parent, lowest first. Numbers may be missing in between.
        /// </summary>
        public int Position { get; set; } = 0;

        /// <summary>
        /// Whether the folder is shown closed. Default false.
        /// </summary>
        public bool Collapsed { get; set; } = false;

        /// <summary>
        /// Level in the tree: 1 at the top.
        /// </summary>
        public int Depth { get; set; } = 1;

        /// <summary>
        /// Conversations directly in the folder, without archived ones.
        /// </summary>
        public int ConversationCount { get; set; } = 0;

        /// <summary>
        /// Folders below this one, at every level.
        /// </summary>
        public int TotalFolders { get; set; } = 0;

        /// <summary>
        /// Conversations in the folder and in every folder below it, without archived ones.
        /// </summary>
        public int TotalConversations { get; set; } = 0;

        /// <summary>
        /// Unread messages in the conversations that TotalConversations counts.
        /// </summary>
        public int TotalUnread { get; set; } = 0;

        /// <summary>
        /// Archived conversations in the folder and in every folder below it. Deleting the folder deletes these too.
        /// </summary>
        public int TotalArchived { get; set; } = 0;

        /// <summary>
        /// Pinned conversations in the folder and in every folder below it, archived ones included.
        /// </summary>
        public int TotalPinned { get; set; } = 0;

        /// <summary>
        /// When the folder was made.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the folder last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.ConversationFolderIdPrefix, 24);
    }
}
