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
    }
}
