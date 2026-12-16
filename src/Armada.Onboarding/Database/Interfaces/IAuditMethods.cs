namespace Armada.Onboarding.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Audit log.
    /// </summary>
    public interface IAuditMethods
    {
        /// <summary>
        /// Append an entry.
        /// </summary>
        /// <param name="entry">Entry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task CreateAsync(AuditEntry entry, CancellationToken token = default);

        /// <summary>
        /// One page, newest first.
        /// </summary>
        /// <param name="accountId">Only this account, or null.</param>
        /// <param name="pageNumber">Page (1-based).</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Page.</returns>
        Task<PagedResult<AuditEntry>> EnumerateAsync(string? accountId, int pageNumber, int pageSize, CancellationToken token = default);
    }
}
