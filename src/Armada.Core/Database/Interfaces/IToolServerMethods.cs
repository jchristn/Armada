namespace Armada.Core.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Registered tool servers (AG-6.10).
    /// </summary>
    public interface IToolServerMethods
    {
        /// <summary>
        /// Store a new server.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server.</returns>
        Task<ToolServer> CreateAsync(ToolServer server, CancellationToken token = default);

        /// <summary>
        /// Store a changed server, its probe result included.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server.</returns>
        Task<ToolServer> UpdateAsync(ToolServer server, CancellationToken token = default);

        /// <summary>
        /// A server of a tenant by id.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Server id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server, or null.</returns>
        Task<ToolServer?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// A server of a tenant by name.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server, or null.</returns>
        Task<ToolServer?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Delete a server and every grant of it.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Server id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it existed.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// One page of servers, by creation time.
        /// </summary>
        /// <param name="query">Paging and dates.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ToolServer>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default);
    }
}
