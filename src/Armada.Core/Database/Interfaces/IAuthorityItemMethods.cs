namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Authority items of employees, with what each reaches. Only AuthorityService writes them.
    /// </summary>
    public interface IAuthorityItemMethods
    {
        /// <summary>
        /// Store an item with its scopes.
        /// </summary>
        /// <param name="item">Item, with its tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item.</returns>
        Task<AuthorityItem> CreateAsync(AuthorityItem item, CancellationToken token = default);

        /// <summary>
        /// Read an item.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Item id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item, or null.</returns>
        Task<AuthorityItem?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Every item of an employee that nobody revoked, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        Task<List<AuthorityItem>> EnumerateHeldAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// Every item that rests on a person's right and that nobody revoked.
        /// </summary>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        Task<List<AuthorityItem>> EnumerateByGrantorAsync(string userId, CancellationToken token = default);

        /// <summary>
        /// One page of an employee's items, revoked ones included, newest first unless the query asks otherwise.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="query">Paging, order and created-time range.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        Task<EnumerationResult<AuthorityItem>> EnumerateAsync(string tenantId, string employeeId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Revoke an item.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Item id.</param>
        /// <param name="userId">Person who revokes it, or null.</param>
        /// <param name="revokedUtc">When (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was revoked already or does not exist.</returns>
        Task<bool> RevokeAsync(string tenantId, string id, string? userId, DateTime revokedUtc, CancellationToken token = default);

        /// <summary>
        /// Record that the owner was told the item stopped.
        /// </summary>
        /// <param name="id">Item id.</param>
        /// <param name="noticeUtc">When (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for the one caller that recorded it.</returns>
        Task<bool> MarkStoppedNoticeAsync(string id, DateTime noticeUtc, CancellationToken token = default);
    }
}
