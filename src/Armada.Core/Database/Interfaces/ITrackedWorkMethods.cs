namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for work tracked by conversations (tracked_work). A conversation tracks an entity at most
    /// once (unique on conversation, entity type, entity id).
    /// </summary>
    public interface ITrackedWorkMethods
    {
        /// <summary>
        /// Start tracking an entity in a conversation, or return the existing row when the conversation already tracks it.
        /// </summary>
        /// <param name="work">Row to create; TenantId, ConversationId, and EntityId are required.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created or existing row.</returns>
        Task<TrackedWork> CreateOrGetAsync(TrackedWork work, CancellationToken token = default);

        /// <summary>
        /// Read a tracked work row.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="id">Tracked work identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The row, or null.</returns>
        Task<TrackedWork?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Update title, status, state, snapshot hash, and change/completion times.
        /// </summary>
        /// <param name="work">Row with updated fields.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated row.</returns>
        Task<TrackedWork> UpdateAsync(TrackedWork work, CancellationToken token = default);

        /// <summary>
        /// Read a conversation's tracked work, newest first.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tracked work rows.</returns>
        Task<List<TrackedWork>> EnumerateByConversationAsync(string tenantId, string conversationId, CancellationToken token = default);

        /// <summary>
        /// Read every Active row of every tenant (tracker sweep).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Active rows, oldest first.</returns>
        Task<List<TrackedWork>> EnumerateActiveAsync(CancellationToken token = default);

        /// <summary>
        /// Read the Active rows tracking one entity (change-driven updates).
        /// </summary>
        /// <param name="entityType">Entity type.</param>
        /// <param name="entityId">Entity identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Matching Active rows.</returns>
        Task<List<TrackedWork>> EnumerateActiveByEntityAsync(TrackedEntityTypeEnum entityType, string entityId, CancellationToken token = default);

        /// <summary>
        /// Read one page of a conversation's tracked work. CreatedDescending (the default) is newest first; the id breaks
        /// ties. The page is cut in the database and TotalRecords counts every row of the conversation.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="state">Only rows in this state, or null for every state.</param>
        /// <param name="query">Page number, page size (1 to 1000), and order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of tracked work rows.</returns>
        Task<EnumerationResult<TrackedWork>> EnumeratePageByConversationAsync(string tenantId, string conversationId, TrackedWorkStateEnum? state, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Count a conversation's tracked work rows.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="state">Only rows in this state, or null for every state.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of rows.</returns>
        Task<long> CountByConversationAsync(string tenantId, string conversationId, TrackedWorkStateEnum? state, CancellationToken token = default);

        /// <summary>
        /// Count the tracked work rows of several conversations with one query.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationIds">Conversation identifiers, one page of them.</param>
        /// <param name="state">Only rows in this state.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of rows by conversation. A conversation without rows is absent.</returns>
        Task<Dictionary<string, int>> CountByConversationsAsync(string tenantId, IReadOnlyList<string> conversationIds, TrackedWorkStateEnum state, CancellationToken token = default);
    }
}
