namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Accounts.
    /// </summary>
    public interface IAccountMethods
    {
        /// <summary>
        /// Insert an account.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account.</returns>
        Task<Account> CreateAsync(Account account, CancellationToken token = default);

        /// <summary>
        /// Read by id.
        /// </summary>
        /// <param name="id">Account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Account or null.</returns>
        Task<Account?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read by tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="admiralId">Admiral id, or null for any.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Account or null.</returns>
        Task<Account?> ReadByTenantAsync(string tenantId, string? admiralId, CancellationToken token = default);

        /// <summary>
        /// Accounts owned by an email.
        /// </summary>
        /// <param name="email">Lowercased email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Accounts.</returns>
        Task<List<Account>> ListByOwnerEmailAsync(string email, CancellationToken token = default);

        /// <summary>
        /// Update an account.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account.</returns>
        Task<Account> UpdateAsync(Account account, CancellationToken token = default);

        /// <summary>
        /// One page of accounts, newest first.
        /// </summary>
        /// <param name="search">Text matched against tenant name, tenant id, owner email and id.</param>
        /// <param name="pageNumber">Page (1-based).</param>
        /// <param name="pageSize">Page size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Page.</returns>
        Task<PagedResult<Account>> EnumerateAsync(string? search, int pageNumber, int pageSize, CancellationToken token = default);

        /// <summary>
        /// Every account.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Accounts.</returns>
        Task<List<Account>> ListAllAsync(CancellationToken token = default);
    }
}
