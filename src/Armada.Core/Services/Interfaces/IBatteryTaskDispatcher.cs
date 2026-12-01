namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Runs one battery task through real dispatch: a voyage on the fixture vessel under the ModelEvaluation pipeline,
    /// pinned to the captain, then waits for the mission to finish. Tests replace it with a canned dispatcher.
    /// </summary>
    public interface IBatteryTaskDispatcher
    {
        /// <summary>
        /// Dispatch the task and wait for it.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What happened. Dispatch failures are reported in the result, not thrown.</returns>
        Task<BatteryDispatchResult> RunAsync(BatteryDispatchRequest request, CancellationToken token = default);

        /// <summary>
        /// Cancel the open missions of battery voyages that no run is waiting for any more (called at startup, when no run
        /// can be executing). Without this, a restart marked its runs Failed while their missions kept running, spending
        /// tokens on work nothing would grade.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of missions cancelled.</returns>
        Task<int> CancelOrphanedAsync(CancellationToken token = default) => Task.FromResult(0);
    }
}
