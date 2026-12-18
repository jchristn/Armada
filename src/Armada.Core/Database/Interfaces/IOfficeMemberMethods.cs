namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Members of the executives' offices. One row for each person and executive.
    /// </summary>
    public interface IOfficeMemberMethods
    {
        /// <summary>
        /// Read one member.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="userId">Person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The member, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an identifier is missing.</exception>
        Task<OfficeMember?> ReadAsync(string tenantId, string employeeId, string userId, CancellationToken token = default);

        /// <summary>
        /// One page of an office's members, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is missing.</exception>
        Task<EnumerationResult<OfficeMember>> EnumerateAsync(string tenantId, string employeeId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// The ids of an office's members.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="maxResults">Most ids to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User ids.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an identifier is missing.</exception>
        Task<List<string>> EnumerateUserIdsAsync(string tenantId, string employeeId, int maxResults, CancellationToken token = default);

        /// <summary>
        /// Add the person, or change whether the person may approve. Who added the member and when stay as they were.
        /// </summary>
        /// <param name="member">Member.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the member is null.</exception>
        Task SetAsync(OfficeMember member, CancellationToken token = default);

        /// <summary>
        /// Remove the person.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="employeeId">Executive.</param>
        /// <param name="userId">Person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the person was no member.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an identifier is missing.</exception>
        Task<bool> DeleteAsync(string tenantId, string employeeId, string userId, CancellationToken token = default);
    }
}
