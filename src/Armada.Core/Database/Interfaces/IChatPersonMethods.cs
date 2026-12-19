namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for linked chat accounts (AG-16.4) and the one-time codes they are linked with.
    /// </summary>
    public interface IChatPersonMethods
    {
        /// <summary>
        /// Store a linked account.
        /// </summary>
        /// <param name="person">Account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account.</returns>
        Task<ChatPerson> CreateAsync(ChatPerson person, CancellationToken token = default);

        /// <summary>
        /// Read a linked account.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account or null.</returns>
        Task<ChatPerson?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read who an account of a chat is.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="accountId">Account, by the provider's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account or null.</returns>
        Task<ChatPerson?> ReadByAccountAsync(string connectionId, string accountId, CancellationToken token = default);

        /// <summary>
        /// One page of the linked accounts of a tenant.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="connectionId">Connection, or null for all.</param>
        /// <param name="userId">Armada user, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ChatPerson>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? connectionId, string? userId, CancellationToken token = default);

        /// <summary>
        /// Record that an account wrote something.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="nowUtc">The time (UTC).</param>
        /// <param name="directChannelId">Its direct conversation with the app, or null to keep the known one.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task TouchAsync(string id, DateTime nowUtc, string? directChannelId = null, CancellationToken token = default);

        /// <summary>
        /// Accounts whose name is to be read again, the longest waiting first.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="namedBeforeUtc">A name that was read before this is old.</param>
        /// <param name="missedBeforeUtc">A name that was not found before this is asked for again.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The accounts.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null or empty.</exception>
        Task<List<ChatPerson>> EnumerateStaleNamesAsync(string connectionId, DateTime namedBeforeUtc, DateTime missedBeforeUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// Keep the name of an account. Without one the last known name stays.
        /// </summary>
        /// <param name="id">Linked account.</param>
        /// <param name="accountName">Name, or null when the provider did not tell it.</param>
        /// <param name="nowUtc">Now (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the id is null or empty.</exception>
        Task RecordNameAsync(string id, string? accountName, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Unlink an account.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was linked.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Store a one-time code. The codes its person made before on the connection, and every code that ran out, are deleted.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <param name="nowUtc">The time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task CreateCodeAsync(ChatLinkCode code, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Use up a one-time code. It works once, and not after its time.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="codeHash">SHA-256 of the code.</param>
        /// <param name="nowUtc">The time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code, or null when there is none that works.</returns>
        Task<ChatLinkCode?> TakeCodeAsync(string connectionId, string codeHash, DateTime nowUtc, CancellationToken token = default);
    }
}
