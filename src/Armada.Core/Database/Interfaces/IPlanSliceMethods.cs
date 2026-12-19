namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for plan slices (AG-6.2, AG-6.3).
    /// </summary>
    public interface IPlanSliceMethods
    {
        /// <summary>
        /// Store a slice, replacing the one with the same plan and number.
        /// </summary>
        /// <param name="slice">Slice.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The slice.</returns>
        Task<PlanSlice> UpsertAsync(PlanSlice slice, CancellationToken token = default);

        /// <summary>
        /// Read one slice.
        /// </summary>
        /// <param name="planId">Plan.</param>
        /// <param name="sliceNumber">Slice, from 1.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The slice, or null.</returns>
        Task<PlanSlice?> ReadAsync(string planId, int sliceNumber, CancellationToken token = default);

        /// <summary>
        /// The slice a mission runs.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The slice, or null.</returns>
        Task<PlanSlice?> ReadByMissionAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// Record on the slice a mission builds the employee revision and the login the mission was launched with. A mission that
        /// builds no slice changes nothing.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="revisionId">Revision, or null to keep what is stored.</param>
        /// <param name="loginId">Login of the captain, or null to keep what is stored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when missionId is null or empty.</exception>
        Task RecordLaunchAsync(string missionId, string? revisionId, string? loginId, CancellationToken token = default);

        /// <summary>
        /// Every slice of a plan, in order.
        /// </summary>
        /// <param name="planId">Plan.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Slices.</returns>
        Task<List<PlanSlice>> EnumerateByPlanAsync(string planId, CancellationToken token = default);
    }
}
