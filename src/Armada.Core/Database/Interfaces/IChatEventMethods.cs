namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for what arrived from a chat (AG-16.13).
    /// </summary>
    public interface IChatEventMethods
    {
        /// <summary>
        /// Store an event, unless the connection has one with its key.
        /// </summary>
        /// <param name="chatEvent">Event.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was stored before.</returns>
        Task<bool> TryCreateAsync(ChatEvent chatEvent, CancellationToken token = default);

        /// <summary>
        /// The events that wait to be handled, oldest first.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The events.</returns>
        Task<List<ChatEvent>> EnumerateReceivedAsync(string connectionId, int limit, CancellationToken token = default);

        /// <summary>
        /// Take an event that waits. Only one caller gets it.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the caller handles it.</returns>
        Task<bool> ClaimAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Store how an event ended and what it became.
        /// </summary>
        /// <param name="chatEvent">Event.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateAsync(ChatEvent chatEvent, CancellationToken token = default);

        /// <summary>
        /// Read the event of a message.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel, by the provider's id.</param>
        /// <param name="messageId">Message, by the provider's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The event or null.</returns>
        Task<ChatEvent?> ReadMessageAsync(string connectionId, string channelId, string messageId, CancellationToken token = default);

        /// <summary>
        /// The events that an earlier Admiral had begun to handle when it stopped.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The events, oldest first.</returns>
        Task<List<ChatEvent>> EnumerateHandlingAsync(string connectionId, CancellationToken token = default);

        /// <summary>
        /// The events that became these messages of conversations.
        /// </summary>
        /// <param name="messageIds">Conversation messages. At most 500 are looked up.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The events.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when the ids are null.</exception>
        Task<List<ChatEvent>> EnumerateByMessagesAsync(IReadOnlyCollection<string> messageIds, CancellationToken token = default);

        /// <summary>
        /// The events that became messages of conversations since a time, newest first.
        /// </summary>
        /// <param name="sinceUtc">Since when.</param>
        /// <param name="limit">Most events.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The events.</returns>
        Task<List<ChatEvent>> EnumerateSaidSinceAsync(DateTime sinceUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// When a person last wrote in a thread, its first message included.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel, by the provider's id.</param>
        /// <param name="threadId">Thread, by the provider's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The time, or null when no message of a person in it is known.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an id is null or empty.</exception>
        Task<DateTime?> ReadLastInThreadAsync(string connectionId, string channelId, string threadId, CancellationToken token = default);

        /// <summary>
        /// Delete the settled events that arrived before a time.
        /// </summary>
        /// <param name="beforeUtc">The time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were deleted.</returns>
        Task<int> DeleteBeforeAsync(DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// Read one event.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Event (che_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The event, or null.</returns>
        Task<ChatEvent?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The channels with messages their employee has not read, the one that waits longest first.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One entry for each link.</returns>
        Task<List<ChatHeard>> EnumerateHeardAsync(CancellationToken token = default);

        /// <summary>
        /// Give the unread messages of a link to a wake. Each is given to one wake only.
        /// </summary>
        /// <param name="linkId">Link.</param>
        /// <param name="wakeId">Wake.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many.</returns>
        Task<int> TakeHeardAsync(string linkId, string wakeId, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Forget the unread messages of a link, because nobody is to read them any more. Their text is deleted.
        /// </summary>
        /// <param name="linkId">Link.</param>
        /// <param name="note">Why.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many.</returns>
        Task<int> DropHeardAsync(string linkId, string note, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Change an unread message as its writer did.
        /// </summary>
        /// <param name="id">Event.</param>
        /// <param name="text">The new text, or null when it was deleted.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was read already.</returns>
        Task<bool> TryEditHeardAsync(string id, string? text, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// The newest messages that a wake read, oldest first.
        /// </summary>
        /// <param name="wakeId">Wake.</param>
        /// <param name="limit">The most.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The messages.</returns>
        Task<List<ChatEvent>> EnumerateByWakeAsync(string wakeId, int limit, CancellationToken token = default);

        /// <summary>
        /// How many messages a wake read.
        /// </summary>
        /// <param name="wakeId">Wake.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number.</returns>
        Task<long> CountByWakeAsync(string wakeId, CancellationToken token = default);
    }
}
