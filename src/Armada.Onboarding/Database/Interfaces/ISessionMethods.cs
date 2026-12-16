namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Portal sessions.
    /// </summary>
    public interface ISessionMethods
    {
        /// <summary>
        /// Insert a session.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The session.</returns>
        Task<PortalSession> CreateAsync(PortalSession session, CancellationToken token = default);

        /// <summary>
        /// Read by token hash.
        /// </summary>
        /// <param name="tokenHash">SHA-256 of the cookie token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Session or null.</returns>
        Task<PortalSession?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default);

        /// <summary>
        /// Update a session (profile fields, expiry).
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The session.</returns>
        Task<PortalSession> UpdateAsync(PortalSession session, CancellationToken token = default);

        /// <summary>
        /// Delete a session.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Delete every session of a user.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        Task<int> DeleteByUserAsync(string tenantId, string userId, CancellationToken token = default);

        /// <summary>
        /// Delete every session of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        Task<int> DeleteByTenantAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Delete expired sessions.
        /// </summary>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        Task<int> DeleteExpiredAsync(DateTime now, CancellationToken token = default);

        /// <summary>
        /// Make every session of a tenant restricted and drop their Admiral tokens (the tenant was suspended or is
        /// pending deletion, so the Admiral no longer accepts them).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sessions changed.</returns>
        Task<int> RestrictByTenantAsync(string tenantId, CancellationToken token = default);
    }
}
