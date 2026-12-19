namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The tools of each host (AG-8.17).
    /// </summary>
    public interface IHostToolchainMethods
    {
        /// <summary>
        /// Replace everything known of one host.
        /// </summary>
        /// <param name="hostId">Host.</param>
        /// <param name="tools">Its tools.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ReplaceForHostAsync(string hostId, IReadOnlyCollection<HostToolchain> tools, CancellationToken token = default);

        /// <summary>
        /// The tools of one host.
        /// </summary>
        /// <param name="hostId">Host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<List<HostToolchain>> ListByHostAsync(string hostId, CancellationToken token = default);

        /// <summary>
        /// One page of tools, by host and name.
        /// </summary>
        /// <param name="query">Paging and filters.</param>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="withAdmiral">Whether the Admiral's own host is listed beside the tenant's.</param>
        /// <param name="hostId">One host, or null for every host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<EnumerationResult<HostToolchain>> EnumerateAsync(EnumerationQuery query, string? tenantId, bool withAdmiral, string? hostId, CancellationToken token = default);
    }
}
