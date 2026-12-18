namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Parks the mission that made a proposal, so it holds no captain and no dock while a person thinks (AG-2.21).
    /// </summary>
    public interface IProposalParking
    {
        /// <summary>
        /// Stop the mission that made a proposal and keep its work.
        /// </summary>
        /// <param name="proposal">Pending proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the mission was stopped.</returns>
        Task<bool> ParkAsync(Proposal proposal, CancellationToken token = default);

        /// <summary>
        /// Start the mission again once nothing it asked for is open. A second call changes nothing.
        /// </summary>
        /// <param name="proposal">Answered proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the mission was started again.</returns>
        Task<bool> ResumeAsync(Proposal proposal, CancellationToken token = default);
    }
}
