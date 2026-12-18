namespace Armada.Core.Services
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Runs the stages of remote employees (AG-4.13). The launcher asks it before it looks for a captain.
    /// </summary>
    public interface IRemoteStageRunner
    {
        /// <summary>
        /// Whether the stage belongs to a remote employee. When it does, the runner has started it, or noted why it waits or
        /// failed, and the launcher does nothing else with it.
        /// </summary>
        /// <param name="mission">A Pending stage that passed admission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the runner took the stage.</returns>
        Task<bool> TryTakeAsync(Mission mission, CancellationToken token);
    }
}
