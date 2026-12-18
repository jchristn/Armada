namespace Armada.Core.Services.Hosting
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Knows whether the host a turn would run on has room for another job.
    /// </summary>
    public interface ITurnPlacement
    {
        /// <summary>
        /// Why the turn has to wait for its host, or null when it does not. A host that is missing altogether is no reason
        /// to wait: the launch reports it.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="captain">Captain it would run on.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wait in one sentence, or null.</returns>
        Task<string?> FindHostWaitAsync(Turn turn, Captain captain, CancellationToken token = default);
    }
}
