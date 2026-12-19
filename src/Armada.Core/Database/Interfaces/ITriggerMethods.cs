namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for triggers (AG-5.7), with their authority kinds, event types and label mappings.
    /// </summary>
    public interface ITriggerMethods
    {
        /// <summary>
        /// Store a trigger with its child rows.
        /// </summary>
        /// <param name="trigger">Trigger.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger.</returns>
        Task<Trigger> CreateAsync(Trigger trigger, CancellationToken token = default);

        /// <summary>
        /// Store a changed trigger and replace its child rows.
        /// </summary>
        /// <param name="trigger">Trigger.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger.</returns>
        Task<Trigger> UpdateAsync(Trigger trigger, CancellationToken token = default);

        /// <summary>
        /// Read a trigger of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger, or null.</returns>
        Task<Trigger?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a trigger by its ID in any tenant: the endpoint knows only the id in its path.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger, or null.</returns>
        Task<Trigger?> ReadByIdAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a trigger of a tenant by name.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trigger, or null.</returns>
        Task<Trigger?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Delete a trigger and its child rows. Its fires stay.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was deleted.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// One page of triggers, newest first unless the query says otherwise.
        /// </summary>
        /// <param name="query">Paging and dates.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Trigger>> EnumerateAsync(EnumerationQuery query, string? tenantId, TriggerCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// The enabled triggers of one kind in every tenant, for the event watcher.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The triggers.</returns>
        Task<List<Trigger>> EnumerateEnabledAsync(TriggerKindEnum kind, CancellationToken token = default);

        /// <summary>
        /// How many triggers a tenant has.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Record when a trigger last received a delivery and how.
        /// </summary>
        /// <param name="id">Trigger.</param>
        /// <param name="firedUtc">When.</param>
        /// <param name="outcome">How it was received.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task RecordFiredAsync(string id, System.DateTime firedUtc, TriggerFireOutcomeEnum outcome, CancellationToken token = default);
    }
}
