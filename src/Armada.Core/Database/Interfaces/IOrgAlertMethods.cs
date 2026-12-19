namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for organization alerts.
    /// </summary>
    public interface IOrgAlertMethods
    {
        /// <summary>
        /// Store an alert, or the new state of the one with the same key.
        /// </summary>
        /// <param name="alert">Alert.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored alert. An alert that exists keeps its id and the time it was created.</returns>
        Task<OrgAlert> SaveAsync(OrgAlert alert, CancellationToken token = default);

        /// <summary>
        /// Read an alert.
        /// </summary>
        /// <param name="id">Alert id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The alert, or null.</returns>
        Task<OrgAlert?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read the alert of a key.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The alert, or null.</returns>
        Task<OrgAlert?> ReadByKeyAsync(string key, CancellationToken token = default);

        /// <summary>
        /// Read the open alerts, newest first.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The alerts.</returns>
        Task<List<OrgAlert>> EnumerateOpenAsync(string? tenantId, CancellationToken token = default);
    }
}
