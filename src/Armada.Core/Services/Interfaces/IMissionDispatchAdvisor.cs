namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Consulted by the Admiral just before a dispatched mission is created: reports overlaps with active work and brief
    /// lint findings, and may chain the mission after an overlapping one (set DependsOnMissionId) when the vessel asks
    /// for it. Advice never blocks a dispatch; an advisor that fails is ignored.
    /// </summary>
    public interface IMissionDispatchAdvisor
    {
        /// <summary>
        /// Advise on a mission that is about to be created. The advisor may set <see cref="Mission.DependsOnMissionId"/>
        /// (only when it is empty and the vessel serializes overlapping missions); it changes nothing else.
        /// </summary>
        /// <param name="mission">The mission, not yet created.</param>
        /// <param name="vessel">Its vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The advice, or null when there is none.</returns>
        Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, CancellationToken token = default);

        /// <summary>
        /// Advise on a mission of a voyage being created, treating the voyage's earlier missions (planned in the same
        /// create, not stored yet) as active work, so overlaps and chaining inside one voyage are found before any row
        /// is written. The default ignores them.
        /// </summary>
        /// <param name="mission">The mission, not yet created.</param>
        /// <param name="vessel">Its vessel.</param>
        /// <param name="planned">Earlier missions of the same voyage, not yet created.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The advice, or null when there is none.</returns>
        Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, IReadOnlyList<Mission> planned, CancellationToken token = default)
            => AdviseAsync(mission, vessel, token);

        /// <summary>
        /// Advise on a mission of a voyage being created, as <see cref="AdviseAsync(Mission, Vessel, IReadOnlyList{Mission}, CancellationToken)"/>,
        /// reusing what the advisor loaded for earlier missions of the same creation (<paramref name="batch"/>). The
        /// default ignores the batch.
        /// </summary>
        /// <param name="mission">The mission, not yet created.</param>
        /// <param name="vessel">Its vessel.</param>
        /// <param name="planned">Earlier missions of the same voyage, not yet created.</param>
        /// <param name="batch">State shared across this voyage creation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The advice, or null when there is none.</returns>
        Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, IReadOnlyList<Mission> planned, MissionDispatchBatch batch, CancellationToken token = default)
            => AdviseAsync(mission, vessel, planned, token);

        /// <summary>
        /// The older active mission a waiting mission should be chained to instead of one that ended, or null when it
        /// overlaps none or the vessel does not chain overlapping missions. The default finds none.
        /// </summary>
        /// <param name="mission">The stored mission that waits.</param>
        /// <param name="vessel">Its vessel.</param>
        /// <param name="excludedIds">Missions it must not be chained to.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Id of the mission to wait for, or null.</returns>
        Task<string?> SuggestEarlierAsync(Mission mission, Vessel vessel, IReadOnlyCollection<string> excludedIds, CancellationToken token = default)
            => Task.FromResult<string?>(null);
    }
}
