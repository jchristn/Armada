namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Reads about the employees of a tenant that the organization advice and stage resolution need.
    /// </summary>
    public interface IOrganizationReadMethods
    {
        /// <summary>
        /// Count the missions of each employee that have not finished.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeIds">Employee ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Count by employee id. An employee with none is left out.</returns>
        Task<Dictionary<string, int>> CountOpenMissionsAsync(string tenantId, IReadOnlyCollection<string> employeeIds, CancellationToken token = default);

        /// <summary>
        /// When each employee last got work, a mission or a turn, since a time.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="sinceUtc">Only work created since.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Time of the latest work by employee id. An employee with none since is left out.</returns>
        Task<Dictionary<string, DateTime>> ReadLastWorkAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// The content hash of the active revision of each employee of a tenant that is not retired.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Hash by employee id.</returns>
        Task<Dictionary<string, string>> ReadContentHashesAsync(string tenantId, CancellationToken token = default);
    }
}
