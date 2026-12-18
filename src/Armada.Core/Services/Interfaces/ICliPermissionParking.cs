namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// What stops and resumes the work behind a command prompt nobody answered in time (AG-2.24). One implementation handles
    /// missions (<see cref="MissionApprovalParking"/>) and one handles the turns of a conversation. The decision itself never
    /// goes through here: a run that asks for the same call again gets it from <see cref="CliPermissionService"/>.
    /// </summary>
    public interface ICliPermissionParking
    {
        /// <summary>
        /// Stop the run that waits for this request and keep its work. The request is marked as parked already.
        /// </summary>
        /// <param name="request">Parked request, still pending.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the run was stopped; false when it goes on without the tool.</returns>
        Task<bool> ParkAsync(CliPermissionRequest request, CancellationToken token = default);

        /// <summary>
        /// Resume the work after a parked request was decided. Called at least once for each answer, so a second call for the
        /// same one changes nothing. Work that waits for another answer keeps waiting.
        /// </summary>
        /// <param name="request">Decided request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the work was started again.</returns>
        Task<bool> ResumeAsync(CliPermissionRequest request, CancellationToken token = default);

        /// <summary>
        /// Resume what waits for no open request any more: an answer whose resumption the Admiral did not live to carry out.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How much work was resumed.</returns>
        Task<int> ReconcileAsync(CancellationToken token = default);
    }
}
