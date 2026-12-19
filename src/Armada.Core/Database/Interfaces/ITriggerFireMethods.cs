namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the fires of triggers (AG-5.7).
    /// </summary>
    public interface ITriggerFireMethods
    {
        /// <summary>
        /// Store a fire. An accepted fire whose delivery id the trigger already has is refused with a
        /// <see cref="Armada.Core.Services.DuplicateEntityException"/>.
        /// </summary>
        /// <param name="fire">Fire.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fire.</returns>
        Task<TriggerFire> CreateAsync(TriggerFire fire, CancellationToken token = default);

        /// <summary>
        /// Store what an accepted fire started: result, message, what started, its batch, its lineage and when.
        /// </summary>
        /// <param name="fire">Fire.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateResultAsync(TriggerFire fire, CancellationToken token = default);

        /// <summary>
        /// Read a fire of a tenant, with its payload.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fire, or null.</returns>
        Task<TriggerFire?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Whether a trigger accepted a delivery of this id before.
        /// </summary>
        /// <param name="triggerId">Trigger.</param>
        /// <param name="deliveryId">Delivery id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for a repeat.</returns>
        Task<bool> ExistsDeliveryAsync(string triggerId, string deliveryId, CancellationToken token = default);

        /// <summary>
        /// One page of fires, newest first unless the query says otherwise, without payloads.
        /// </summary>
        /// <param name="query">Paging and dates.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="criteria">Filters (trigger and outcome), or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<TriggerFire>> EnumerateAsync(EnumerationQuery query, string? tenantId, TriggerCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// The accepted fires that wait in a batch, oldest first, with their payloads.
        /// </summary>
        /// <param name="limit">The most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fires.</returns>
        Task<List<TriggerFire>> EnumerateWaitingAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// The newest fires of a trigger that were not tests, without payloads.
        /// </summary>
        /// <param name="triggerId">Trigger.</param>
        /// <param name="limit">The most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fires, newest first.</returns>
        Task<List<TriggerFire>> EnumerateRecentAsync(string triggerId, int limit, CancellationToken token = default);

        /// <summary>
        /// Delete the fires that were recorded before an instant. A fire that still waits for its batch is kept.
        /// </summary>
        /// <param name="beforeUtc">The instant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        Task<int> DeleteBeforeAsync(DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// How many batches of fires were told to an employee on its thread since an instant, because it has no standing order
        /// to wake. Each started a turn and wrote no wake row.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee, or null for the whole tenant.</param>
        /// <param name="sinceUtc">The instant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountToldSinceAsync(string tenantId, string? employeeId, DateTime sinceUtc, CancellationToken token = default);
    }
}
