namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Outward posts (AG-8.18).
    /// </summary>
    public interface IOutwardPostMethods
    {
        /// <summary>
        /// Store a post before it is sent.
        /// </summary>
        /// <param name="post">Post.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<OutwardPost> CreateAsync(OutwardPost post, CancellationToken token = default);

        /// <summary>
        /// Store what became of a post.
        /// </summary>
        /// <param name="post">Post.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SettleAsync(OutwardPost post, CancellationToken token = default);

        /// <summary>
        /// Mark the posts that were made before a time and are still being sent as unconfirmed.
        /// </summary>
        /// <param name="beforeUtc">Time (UTC).</param>
        /// <param name="message">What to say about them.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many changed.</returns>
        Task<int> SettleInterruptedAsync(DateTime beforeUtc, string message, CancellationToken token = default);

        /// <summary>
        /// A post, or null.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<OutwardPost?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Posts to a channel since a time that were not refused, by one employee or by everyone.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="channel">Channel.</param>
        /// <param name="employeeId">Employee, or null for everyone.</param>
        /// <param name="sinceUtc">Since when.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<long> CountSinceAsync(string tenantId, string channel, string? employeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// The posts made for a release, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<List<OutwardPost>> ListByReleaseAsync(string tenantId, string releaseId, int limit, CancellationToken token = default);

        /// <summary>
        /// One page of posts.
        /// </summary>
        /// <param name="query">Paging and filters.</param>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<EnumerationResult<OutwardPost>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? releaseId, CancellationToken token = default);
    }
}
