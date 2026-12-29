namespace Armada.Core.Models
{
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/conversation-folders/enumerate.
    /// </summary>
    public class ConversationFolderEnumerateRequest : PagedQuery
    {
        /// <summary>
        /// Executive (emp_ prefix) whose folders to return, or null for every one.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Instantiate. A page holds every folder of one executive by default.
        /// </summary>
        public ConversationFolderEnumerateRequest() : base(ConversationFolder.MaxFolders, CollectionLimits.MaxPageSize)
        {
        }
    }
}
