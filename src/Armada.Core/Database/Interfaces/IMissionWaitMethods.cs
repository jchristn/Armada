namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The waits of missions whose run has ended (AG-7.8).
    /// </summary>
    public interface IMissionWaitMethods
    {
        /// <summary>
        /// Save a wait, replacing the one the mission had.
        /// </summary>
        /// <param name="wait">Wait.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetAsync(MissionWait wait, CancellationToken token = default);

        /// <summary>
        /// Read the wait of a mission.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wait, or null.</returns>
        Task<MissionWait?> ReadAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// The waits, oldest first.
        /// </summary>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The waits.</returns>
        Task<List<MissionWait>> EnumerateAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Remove the wait of a mission.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteAsync(string missionId, CancellationToken token = default);
    }
}
