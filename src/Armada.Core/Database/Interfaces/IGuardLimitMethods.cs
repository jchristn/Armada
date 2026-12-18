namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the guard limits that people set, and for what the ping-pong guard counts.
    /// </summary>
    public interface IGuardLimitMethods
    {
        /// <summary>
        /// Set a limit, replacing the one with the same scope and setting.
        /// </summary>
        /// <param name="limit">The limit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetAsync(GuardLimit limit, CancellationToken token = default);

        /// <summary>
        /// Remove a limit.
        /// </summary>
        /// <param name="scopeId">Tenant, employee or lineage id.</param>
        /// <param name="setting">Name of the setting.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when there was none.</returns>
        Task<bool> DeleteAsync(string scopeId, string setting, CancellationToken token = default);

        /// <summary>
        /// The limits set for a tenant and its teams, or for one lineage.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="lineageId">A root lineage whose limits are returned too, or null for none of the lineages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limits.</returns>
        Task<List<GuardLimit>> EnumerateAsync(string tenantId, string? lineageId, CancellationToken token = default);

        /// <summary>
        /// The limits given to one root lineage.
        /// </summary>
        /// <param name="lineageId">Root lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limits.</returns>
        Task<List<GuardLimit>> EnumerateForLineageAsync(string lineageId, CancellationToken token = default);

        /// <summary>
        /// The lowest limit that is set and switched on for any of some settings, over every scope.
        /// </summary>
        /// <param name="settings">Names of the settings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limit, or null when none is set.</returns>
        Task<long?> LowestAsync(IReadOnlyList<string> settings, CancellationToken token = default);

        /// <summary>
        /// Count one exchange of a pair about a subject.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="guard">The guard that counts.</param>
        /// <param name="subject">What it is about.</param>
        /// <param name="pair">The pair, the same string whoever sends.</param>
        /// <param name="lineageId">The lineage, or null.</param>
        /// <param name="nowUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count with this one.</returns>
        Task<long> CountExchangeAsync(string? tenantId, GuardEnum guard, string subject, string pair, string? lineageId, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Record that a subject reached a state. The first time it holds that state, its exchange counters start over.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="subject">The subject.</param>
        /// <param name="state">The state, the same string each time: a finding's state, the tree of a commit.</param>
        /// <param name="nowUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the subject held the state before, which resets nothing.</returns>
        Task<bool> RecordStateAsync(string? tenantId, string subject, string state, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Record that the work of a lineage reached a state, such as the tree of a commit. The first time, the exchange counters of
        /// the lineage start over.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="state">The state.</param>
        /// <param name="nowUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the lineage held the state before, which resets nothing.</returns>
        Task<bool> RecordLineageStateAsync(string? tenantId, string lineageId, string state, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Delete the counters and states that nothing touched since a time.
        /// </summary>
        /// <param name="beforeUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteStaleAsync(DateTime beforeUtc, CancellationToken token = default);
    }
}
