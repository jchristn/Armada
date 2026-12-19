namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Puts a mission into a waiting status and starts it again (AG-7.8). The run ends, the work is committed, the captain is
    /// free, and no seat, budget or recovery allowance is used while it waits.
    /// </summary>
    public interface IMissionWaiting
    {
        /// <summary>
        /// Where a manager is told that a mission waits. Null until the Admiral's turns start.
        /// </summary>
        IManagementTurns? Turns { get; set; }

        /// <summary>
        /// End the run of a mission and let the mission wait.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="status">Waiting status: WaitingForApproval, AwaitingAnswer or AwaitingAmendment.</param>
        /// <param name="referenceId">What it waits for.</param>
        /// <param name="what">What it waits for, in a few words for the event and the log.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the mission does not run or its run could not be stopped; it then goes on.</returns>
        /// <exception cref="System.ArgumentException">status is not a waiting status.</exception>
        Task<bool> ParkAsync(string? missionId, MissionStatusEnum status, string referenceId, string what, CancellationToken token = default);

        /// <summary>
        /// Start a waiting mission again, with a note its next run reads. Nothing happens when the mission no longer waits in
        /// the status given.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="status">The status it waits in.</param>
        /// <param name="note">What was asked and what was answered.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was started again.</returns>
        Task<bool> ResumeAsync(string? missionId, MissionStatusEnum status, string note, CancellationToken token = default);

        /// <summary>
        /// Give back the docks that were kept long enough, tell the managers of missions that have waited long enough, and drop
        /// the waits that are over.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many docks were given back and managers told.</returns>
        Task<int> SweepAsync(CancellationToken token = default);
    }
}
