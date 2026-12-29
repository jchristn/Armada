namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// Folders of conversations. Every change to the folders of one person with one executive runs alone, and the rules of the
    /// tree are checked inside it, so that two moves at the same time cannot make a loop or pass a limit.
    /// </summary>
    public interface IConversationFolderMethods
    {
        /// <summary>
        /// Store a new folder at the top of its parent.
        /// </summary>
        /// <param name="folder">Folder with its owner, executive, name and parent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored folder.</returns>
        /// <exception cref="ArgumentNullException">Thrown when folder is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the parent does not exist for the owner and executive.</exception>
        /// <exception cref="ConversationFolderRefusedException">Thrown when a limit is reached.</exception>
        Task<ConversationFolder> CreateAsync(ConversationFolder folder, CancellationToken token = default);

        /// <summary>
        /// Read one folder of a person, without counts.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="id">Folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folder, or null.</returns>
        Task<ConversationFolder?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Every folder of a person in tree order, with counts.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="employeeId">Executive, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folders.</returns>
        Task<List<ConversationFolder>> EnumerateAsync(string tenantId, string userId, string? employeeId, CancellationToken token = default);

        /// <summary>
        /// Rename, collapse or expand, and move a folder.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="id">Folder.</param>
        /// <param name="change">What changes; null fields stay.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the folder does not exist for the person.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        /// <exception cref="ArgumentException">Thrown when BeforeFolderId does not have the same parent as the result.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the new parent does not exist for the owner and executive.</exception>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the move would make a loop or a tree that is too deep.</exception>
        Task<bool> UpdateAsync(string tenantId, string userId, string id, ConversationFolderUpdateRequest change, CancellationToken token = default);

        /// <summary>
        /// Delete a folder and move its subfolders and conversations up one level.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="id">Folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the folder does not exist for the person.</returns>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the folder above cannot take the conversations.</exception>
        Task<bool> DissolveAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Delete a folder that holds nothing.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="id">Folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the folder was deleted; false when it holds something or does not exist.</returns>
        Task<bool> DeleteEmptyAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Identifiers of the conversations directly in a folder, archived ones included, in order.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="id">Folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The identifiers.</returns>
        Task<List<string>> EnumerateConversationIdsAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Put conversations in a folder, change their order there, or take them out. All of them move, or none.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="conversationIds">Conversations, in the order they get.</param>
        /// <param name="folderId">Folder, or null to take them out of theirs.</param>
        /// <param name="beforeConversationId">Conversation in the folder to put them in front of; null for the top, empty for the end.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executives whose conversations moved.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversationIds is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a conversation is with another executive, or the place is not in the folder.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the folder or a conversation does not exist for the person.</exception>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the folder would hold too many.</exception>
        Task<List<string>> MoveConversationsAsync(string tenantId, string userId, IReadOnlyList<string> conversationIds, string? folderId, string? beforeConversationId, CancellationToken token = default);
    }
}
