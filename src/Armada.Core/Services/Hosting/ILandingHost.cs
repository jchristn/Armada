namespace Armada.Core.Services.Hosting
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The landing work the Admiral's health check hands to the host (R17-3.1): pull request reconciliation, the one
    /// landing reconciler sweep, and resuming a landing whose handoff was lost.
    /// Thread safety: implementations must be safe to call from any thread.
    /// </summary>
    public interface ILandingHost
    {
        /// <summary>
        /// Check whether a PullRequestOpen mission's pull request was merged or closed and move the mission on.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the mission was reconciled (moved to Complete or LandingFailed).</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when mission is null.</exception>
        Task<bool> ReconcilePullRequestAsync(Mission mission, CancellationToken token = default);

        /// <summary>
        /// One sweep of the landing reconciler over unlanded missions.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of missions changed.</returns>
        Task<int> ReconcileLandingsAsync(CancellationToken token = default);

        /// <summary>
        /// Run the landing of a WorkProduced mission again, for a mission whose landing handoff was lost.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a landing ran; false flags the mission LandingFailed instead.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when missionId is null or empty.</exception>
        Task<bool> ResumeLandingAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// Whether a landing of the mission runs now, or waits for another landing on the same target.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>True while it runs.</returns>
        bool IsLanding(string missionId);
    }
}
