namespace Armada.Core.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the record of reveals. Rows are added and never changed.
    /// </summary>
    public interface IRevealMethods
    {
        /// <summary>
        /// Whether a reveal was recorded, for one that a Harbor reports again.
        /// </summary>
        /// <param name="id">Reveal (rvl_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was.</returns>
        /// <exception cref="System.ArgumentNullException">The identifier is missing.</exception>
        Task<bool> ExistsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Record a reveal.
        /// </summary>
        /// <param name="reveal">Reveal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored record.</returns>
        Task<Reveal> CreateAsync(Reveal reveal, CancellationToken token = default);

        /// <summary>
        /// List reveals, newest first unless the query says otherwise.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="ownerUserId">Only what belongs to this user or what this user was shown, or null for everything.</param>
        /// <param name="query">Paging, order and creation time filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        Task<EnumerationResult<Reveal>> EnumerateAsync(string? tenantId, string? ownerUserId, EnumerationQuery query, CancellationToken token = default);
    }
}
