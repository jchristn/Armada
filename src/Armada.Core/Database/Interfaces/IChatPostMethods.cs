namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for what Armada posts to a chat (AG-16.13).
    /// </summary>
    public interface IChatPostMethods
    {
        /// <summary>
        /// Store a post, unless the connection has one with its source key.
        /// </summary>
        /// <param name="post">Post.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was stored before.</returns>
        Task<bool> TryCreateAsync(ChatPost post, CancellationToken token = default);

        /// <summary>
        /// Read a post.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The post or null.</returns>
        Task<ChatPost?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The posts of a connection in one state, oldest first.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="state">State.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The posts.</returns>
        Task<List<ChatPost>> EnumerateByStateAsync(string connectionId, ChatPostStateEnum state, int limit, CancellationToken token = default);

        /// <summary>
        /// One page of the posts of a tenant.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="connectionId">Connection, or null for all.</param>
        /// <param name="state">State, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ChatPost>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? connectionId, ChatPostStateEnum? state, CancellationToken token = default);

        /// <summary>
        /// Store where a post is, when it is tried next and what the provider answered.
        /// </summary>
        /// <param name="post">Post.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateAsync(ChatPost post, CancellationToken token = default);

        /// <summary>
        /// Whether a message at the provider is one Armada posted.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel, by the provider's id.</param>
        /// <param name="messageId">Message, by the provider's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it is.</returns>
        Task<bool> IsOwnAsync(string connectionId, string channelId, string messageId, CancellationToken token = default);

        /// <summary>
        /// Count the posts sent to a channel since a time.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel, by the provider's id.</param>
        /// <param name="sinceUtc">Since when (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountSentSinceAsync(string connectionId, string channelId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Count the posts of employees that a thread got after a time. The parts of one text count once.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel, by the provider's id.</param>
        /// <param name="threadId">Thread, by the provider's id.</param>
        /// <param name="sinceUtc">After when, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an id is null or empty.</exception>
        Task<int> CountInThreadAsync(string connectionId, string channelId, string threadId, DateTime? sinceUtc, CancellationToken token = default);

        /// <summary>
        /// How many texts an employee put in a linked channel by itself.
        /// </summary>
        /// <param name="linkId">Link.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="sinceUtc">From this time on.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many. A text in several parts counts once.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an id is null or empty.</exception>
        Task<int> CountByEmployeeSinceAsync(string linkId, string employeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// The post behind a message of the chat service.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel at the service.</param>
        /// <param name="messageId">Message at the service.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The post, or null when Armada did not write that message.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an id is null or empty.</exception>
        Task<ChatPost?> ReadByMessageAsync(string connectionId, string channelId, string messageId, CancellationToken token = default);

        /// <summary>
        /// The post with a source key.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="sourceKey">Source key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The post, or null.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an argument is null or empty.</exception>
        Task<ChatPost?> ReadBySourceAsync(string connectionId, string sourceKey, CancellationToken token = default);

        /// <summary>
        /// The post with which an exchange between employees began in a channel.
        /// </summary>
        /// <param name="messageThreadId">Message thread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The post, or null when the thread did not begin in a channel.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when the id is null or empty.</exception>
        Task<ChatPost?> ReadFirstOfMessageThreadAsync(string messageThreadId, CancellationToken token = default);

        /// <summary>
        /// The employees that a feed showed in one piece of work, the latest first.
        /// </summary>
        /// <param name="linkId">Link.</param>
        /// <param name="lineageId">Lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Employee ids.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an id is null or empty.</exception>
        Task<List<string>> EnumerateSpeakersAsync(string linkId, string lineageId, CancellationToken token = default);

        /// <summary>
        /// The cards of a channel whose item still waits, the oldest first.
        /// </summary>
        /// <param name="linkId">Link.</param>
        /// <param name="channelId">Channel.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The posts.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an id is null or empty.</exception>
        Task<List<ChatPost>> EnumerateOpenCardsAsync(string linkId, string channelId, int limit, CancellationToken token = default);

        /// <summary>
        /// How many cards an item had in a channel. It gets another when it waits again.
        /// </summary>
        /// <param name="linkId">Link.</param>
        /// <param name="channelId">Channel.</param>
        /// <param name="itemId">Item.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an id is null or empty.</exception>
        Task<int> CountCardsAsync(string linkId, string channelId, string itemId, CancellationToken token = default);

        /// <summary>
        /// Change an open card, unless somebody changed it first. Of two people that click, one gets true.
        /// </summary>
        /// <param name="post">The post with its new card, version and state.</param>
        /// <param name="seenVersion">The version the change is based on.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was changed.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when the post is null.</exception>
        Task<bool> SaveCardAsync(ChatPost post, int seenVersion, CancellationToken token = default);

        /// <summary>
        /// Sent cards that are to be changed in their channel now.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="nowUtc">Now (UTC).</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The posts.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when the connection is null or empty.</exception>
        Task<List<ChatPost>> EnumerateUpdatesDueAsync(string connectionId, System.DateTime nowUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// Note that the channel shows a version of a card, or when to try again. A newer version stays due.
        /// </summary>
        /// <param name="id">Post.</param>
        /// <param name="shownVersion">The version.</param>
        /// <param name="nextUtc">When to try again (UTC), or null when it is shown.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when the id is null or empty.</exception>
        Task RecordUpdateAsync(string id, int shownVersion, System.DateTime? nextUtc, CancellationToken token = default);

        /// <summary>
        /// Delete the finished posts made before a time.
        /// </summary>
        /// <param name="beforeUtc">The time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were deleted.</returns>
        Task<int> DeleteFinishedBeforeAsync(DateTime beforeUtc, CancellationToken token = default);
    }
}
