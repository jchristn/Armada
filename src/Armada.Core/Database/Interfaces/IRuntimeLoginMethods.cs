namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for runtime logins (runtime_logins) and the captain bindings that point at them
    /// (captains.login_id). The write-only API key on <see cref="RuntimeLogin"/> is never stored. Where a method takes a
    /// nullable tenant id, null means every tenant (an administrator's view); otherwise rows of other tenants are never
    /// read, counted or changed.
    /// </summary>
    public interface IRuntimeLoginMethods
    {
        /// <summary>
        /// Insert a login.
        /// </summary>
        /// <param name="login">Login to insert.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The inserted login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        Task<RuntimeLogin> CreateAsync(RuntimeLogin login, CancellationToken token = default);

        /// <summary>
        /// Read a login by id in any tenant.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        Task<RuntimeLogin?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a login by id within one tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null when it does not exist in that tenant.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        Task<RuntimeLogin?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read the login with this name, compared without regard to case, for one tenant, host and runtime.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for logins without a tenant.</param>
        /// <param name="harborId">Harbor id, or null for the Admiral host.</param>
        /// <param name="runtime">Runtime.</param>
        /// <param name="name">Login name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null or empty.</exception>
        Task<RuntimeLogin?> ReadByNameAsync(string? tenantId, string? harborId, AgentRuntimeEnum runtime, string name, CancellationToken token = default);

        /// <summary>
        /// Update every stored column of a login by id.
        /// </summary>
        /// <param name="login">Login with its new values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        Task<RuntimeLogin> UpdateAsync(RuntimeLogin login, CancellationToken token = default);

        /// <summary>
        /// Set every login hosted on a Harbor to <see cref="RuntimeLoginStatusEnum.Unreachable"/>, for example when the
        /// Harbor is deleted. Logins are kept, not deleted.
        /// </summary>
        /// <param name="harborId">Harbor id.</param>
        /// <param name="statusDetail">Status detail to record, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of logins changed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="harborId"/> is null or empty.</exception>
        Task<int> MarkHarborUnreachableAsync(string harborId, string? statusDetail, CancellationToken token = default);

        /// <summary>
        /// Delete a login by id in any tenant. Bound captains are not changed; callers move or unbind them first.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Delete a login by id within one tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        Task DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Whether a login with this id exists in any tenant.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it exists.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        Task<bool> ExistsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Every login of a tenant, or of every tenant when <paramref name="tenantId"/> is null, ordered by name.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The logins.</returns>
        Task<List<RuntimeLogin>> EnumerateAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// One page of logins visible through <paramref name="scope"/> and matching <paramref name="filter"/>, counted and
        /// cut in the data source. Ordered by <see cref="RuntimeLoginFilter.SortBy"/> in the query's direction, with the id
        /// as the tie-break. CreatedAfter and CreatedBefore apply.
        /// </summary>
        /// <param name="query">Paging, order direction and created-time window.</param>
        /// <param name="filter">Filters and sort field.</param>
        /// <param name="scope">Caller visibility.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page with exact totals.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        Task<EnumerationResult<RuntimeLogin>> EnumeratePageAsync(EnumerationQuery query, RuntimeLoginFilter filter, ScopedEnumerationFilter scope, CancellationToken token = default);

        /// <summary>
        /// Number of captains bound to a login.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="loginId">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Bound captain count.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loginId"/> is null or empty.</exception>
        Task<int> CountCaptainsAsync(string? tenantId, string loginId, CancellationToken token = default);

        /// <summary>
        /// Number of bound captains per login, keyed by login id. Logins without captains are absent.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Counts keyed by login id.</returns>
        Task<Dictionary<string, int>> CountCaptainsByLoginAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// Point every captain bound to <paramref name="loginId"/> at <paramref name="replacementLoginId"/>, or unbind them
        /// when it is null.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="loginId">Login the captains are bound to.</param>
        /// <param name="replacementLoginId">New login, or null to unbind.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of captains changed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loginId"/> is null or empty.</exception>
        Task<int> ReassignCaptainsAsync(string? tenantId, string loginId, string? replacementLoginId, CancellationToken token = default);
    }
}
