namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for vessel scaffolds (AG-6.16).
    /// </summary>
    public interface IVesselScaffoldMethods
    {
        /// <summary>
        /// Store a scaffold.
        /// </summary>
        /// <param name="scaffold">Scaffold.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scaffold.</returns>
        Task<VesselScaffold> CreateAsync(VesselScaffold scaffold, CancellationToken token = default);

        /// <summary>
        /// Read a scaffold.
        /// </summary>
        /// <param name="id">Scaffold id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scaffold, or null.</returns>
        Task<VesselScaffold?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// The scaffold a mission writes, or null.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scaffold, or null.</returns>
        Task<VesselScaffold?> ReadByMissionAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// The missions that scaffolds still wait for, oldest first.
        /// </summary>
        /// <param name="beforeUtc">Leave out scaffolds that changed after this: their mission may not be stored yet.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Mission ids.</returns>
        Task<List<string>> EnumerateWaitingMissionsAsync(DateTime beforeUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// Store what changed: state, directory, mission, remote, vessel and error.
        /// </summary>
        /// <param name="scaffold">Scaffold.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateAsync(VesselScaffold scaffold, CancellationToken token = default);

        /// <summary>
        /// Claim a scaffold for publishing: Scaffolding becomes Publishing, once.
        /// </summary>
        /// <param name="id">Scaffold id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for the one caller that claimed it.</returns>
        Task<bool> TryStartPublishingAsync(string id, CancellationToken token = default);
    }
}
