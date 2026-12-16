namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Email to tenant and user map of people seen signing in.
    /// </summary>
    public interface IAccountUserMethods
    {
        /// <summary>
        /// Insert or update an entry.
        /// </summary>
        /// <param name="user">Entry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpsertAsync(AccountUser user, CancellationToken token = default);

        /// <summary>
        /// Entries for an email.
        /// </summary>
        /// <param name="email">Lowercased email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Entries.</returns>
        Task<List<AccountUser>> ListByEmailAsync(string email, CancellationToken token = default);

        /// <summary>
        /// Entry for an email in a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="email">Lowercased email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Entry or null.</returns>
        Task<AccountUser?> ReadAsync(string tenantId, string email, CancellationToken token = default);

        /// <summary>
        /// Remove a tenant's entries.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteByTenantAsync(string tenantId, CancellationToken token = default);
    }
}
