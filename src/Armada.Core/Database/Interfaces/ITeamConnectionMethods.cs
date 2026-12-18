namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for team connections (AG-3.11).
    /// </summary>
    public interface ITeamConnectionMethods
    {
        /// <summary>
        /// Store a connection. The pair is stored with the smaller employee ID first.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection.</returns>
        Task<TeamConnection> CreateAsync(TeamConnection connection, CancellationToken token = default);

        /// <summary>
        /// Read a connection.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection, or null.</returns>
        Task<TeamConnection?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read the connection between two employees, in either order.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="firstEmployeeId">One employee.</param>
        /// <param name="secondEmployeeId">The other.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection, or null.</returns>
        Task<TeamConnection?> ReadPairAsync(string tenantId, string firstEmployeeId, string secondEmployeeId, CancellationToken token = default);

        /// <summary>
        /// Delete a connection.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when one was deleted.</returns>
        Task<bool> DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Every connection of a tenant, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Connections.</returns>
        Task<List<TeamConnection>> EnumerateAllAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// One page of the connections of a tenant.
        /// </summary>
        /// <param name="query">Paging and order.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="touching">When set, only connections one of whose employees is in this list.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<TeamConnection>> EnumeratePageAsync(EnumerationQuery query, string tenantId, IReadOnlyList<string>? touching = null, CancellationToken token = default);
    }
}
