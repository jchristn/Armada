namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Trials and shadow runs of revisions. Only TrialService writes them.
    /// </summary>
    public interface IRetuneTrialMethods
    {
        /// <summary>
        /// Store a trial.
        /// </summary>
        /// <param name="trial">Trial, with its tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial.</returns>
        Task<RetuneTrial> CreateAsync(RetuneTrial trial, CancellationToken token = default);

        /// <summary>
        /// Write a trial's state, outcome, counts and ends.
        /// </summary>
        /// <param name="trial">Trial.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was written.</returns>
        Task<bool> UpdateAsync(RetuneTrial trial, CancellationToken token = default);

        /// <summary>
        /// Read a trial.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Trial id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial, or null.</returns>
        Task<RetuneTrial?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The shadow run whose replays a voyage holds.
        /// </summary>
        /// <param name="voyageId">Voyage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The shadow run, or null when the voyage is none.</returns>
        Task<RetuneTrial?> ReadByVoyageAsync(string voyageId, CancellationToken token = default);

        /// <summary>
        /// The running trials of every tenant, oldest first.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trials.</returns>
        Task<List<RetuneTrial>> EnumerateRunningAsync(CancellationToken token = default);

        /// <summary>
        /// A page of a tenant's trials, newest first unless the query asks otherwise.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeIds">Only trials of these employees, or null for all.</param>
        /// <param name="kind">Only this kind, or null.</param>
        /// <param name="state">Only this state, or null.</param>
        /// <param name="query">Paging and dates.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<RetuneTrial>> EnumerateAsync(string tenantId, IReadOnlyCollection<string>? employeeIds, RetuneTrialKindEnum? kind, RetuneTrialStateEnum? state, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// How many missions shadow runs of a tenant replayed since a moment.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="sinceUtc">Since (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountReplaysSinceAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default);
    }
}
