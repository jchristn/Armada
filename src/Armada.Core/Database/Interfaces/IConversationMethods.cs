namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for conversations (conversations). Owner-scoped reads take the tenant and the
    /// owning user; a conversation of another user is never returned.
    /// </summary>
    public interface IConversationMethods
    {
        /// <summary>
        /// Create a conversation.
        /// </summary>
        /// <param name="conversation">Conversation to create; TenantId and UserId are required.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created conversation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the conversation is null.</exception>
        /// <exception cref="ArgumentException">Thrown when TenantId or UserId is missing.</exception>
        Task<Conversation> CreateAsync(Conversation conversation, CancellationToken token = default);

        /// <summary>
        /// Read a conversation owned by a user.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="userId">Owning user identifier.</param>
        /// <param name="id">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation, or null when it does not exist or belongs to someone else.</returns>
        Task<Conversation?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a conversation by id regardless of owner (server-internal use: MCP gate, work tracker).
        /// </summary>
        /// <param name="id">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation, or null.</returns>
        Task<Conversation?> ReadByIdAsync(string id, CancellationToken token = default);

        /// <summary>
        /// List unpinned conversations, across all tenants and users, whose last activity (the last message, or creation
        /// when the conversation has no messages) is before a cutoff, oldest first. Used by retention pruning.
        /// </summary>
        /// <param name="inactiveBeforeUtc">Activity cutoff (UTC).</param>
        /// <param name="includeArchived">Whether archived conversations are included.</param>
        /// <param name="maxResults">Maximum rows to return; clamped to 1..1000.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Matching conversations, oldest activity first.</returns>
        Task<List<Conversation>> EnumerateInactiveAsync(DateTime inactiveBeforeUtc, bool includeArchived, int maxResults, CancellationToken token = default);

        /// <summary>
        /// Archive one conversation if it is unpinned and its last activity is still before a cutoff. Changes nothing else of it.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="inactiveBeforeUtc">Activity cutoff (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was archived.</returns>
        Task<bool> ArchiveIfInactiveAsync(string id, DateTime inactiveBeforeUtc, CancellationToken token = default);

        /// <summary>
        /// List conversations, across all tenants, that hold a reading dock (AG-3.13) and are archived or whose last
        /// activity is before a cutoff, oldest first. Used by the reading dock sweep.
        /// </summary>
        /// <param name="idleBeforeUtc">Activity cutoff (UTC).</param>
        /// <param name="maxResults">Maximum rows to return; clamped to 1..1000.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Matching conversations, oldest activity first.</returns>
        Task<List<Conversation>> EnumerateIdleDocksAsync(DateTime idleBeforeUtc, int maxResults, CancellationToken token = default);

        /// <summary>
        /// Update the user-editable fields of a conversation (title, captain, auto-approve, summary, pinned, archived). Message
        /// and unread counters are maintained by message creation and <see cref="MarkReadAsync"/>, never by this method.
        /// </summary>
        /// <param name="conversation">Conversation with updated fields.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated conversation as stored.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the conversation is null.</exception>
        Task<Conversation> UpdateAsync(Conversation conversation, CancellationToken token = default);

        /// <summary>
        /// Set or clear a conversation's CLI tool permission policy override. <see cref="UpdateAsync"/> never writes this
        /// column.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Conversation identifier.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a row was updated.</returns>
        Task<bool> UpdateCliPermissionPolicyAsync(string tenantId, string id, CliPermissionPolicyEnum? policy, CancellationToken token = default);

        /// <summary>
        /// Enumerate a user's conversations: pinned first, then most recent activity (last message, else creation) first.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="userId">Owning user identifier.</param>
        /// <param name="request">Paging, search, and archive filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A page of conversations.</returns>
        Task<EnumerationResult<Conversation>> EnumerateAsync(string tenantId, string userId, ConversationEnumerateRequest request, CancellationToken token = default);

        /// <summary>
        /// Delete a conversation and, in one transaction, its messages, tool calls, proposals, and tracked-work rows. The work
        /// itself (voyages, missions, runs) is untouched.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="userId">Owning user identifier.</param>
        /// <param name="id">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a conversation was deleted.</returns>
        Task<bool> DeleteAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Reset a conversation's unread counter to zero.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="userId">Owning user identifier.</param>
        /// <param name="id">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the conversation exists and was updated.</returns>
        Task<bool> MarkReadAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Mark a conversation unread: set its unread counter to one when it is zero, and leave a non-zero counter alone.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="userId">Owning user identifier.</param>
        /// <param name="id">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the conversation exists and was updated.</returns>
        Task<bool> MarkUnreadAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Count one more unread message on a conversation (atomic), for a message whose content arrives after it was
        /// created, such as a captain reply that fills in its reserved placeholder.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the conversation exists and was updated.</returns>
        Task<bool> IncrementUnreadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Put every conversation of a tenant that has no executive into this one's office (conversations from before 2.0.0).
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="employeeId">The tenant's built-in executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Conversations changed.</returns>
        Task<int> AssignExecutiveAsync(string tenantId, string employeeId, CancellationToken token = default);
    }
}
