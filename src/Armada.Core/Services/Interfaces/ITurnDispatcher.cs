namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Starts queued turns. The Admiral's one dispatcher implements it, so turns and missions are counted against the same
    /// limits of captain, runtime, endpoint, login, tenant and host.
    /// </summary>
    public interface ITurnDispatcher
    {
        /// <summary>
        /// Wait until a queued turn is admitted. While it waits, the turn's WaitReason and WaitDetail say why. The caller
        /// runs the turn when it is admitted, ends it through <see cref="Armada.Core.Services.TurnService.EndAsync"/>, and
        /// then calls <see cref="SlotFreed"/>.
        /// </summary>
        /// <param name="turn">The stored, queued turn.</param>
        /// <param name="token">Cancels the wait. The turn may have been admitted at the same moment, so the caller ends it either way.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="System.OperationCanceledException">Thrown when the wait was cancelled.</exception>
        Task<TurnAdmission> WaitForAdmissionAsync(Turn turn, CancellationToken token = default);

        /// <summary>
        /// A turn ended: look again at the work that waits. Returns at once.
        /// </summary>
        void SlotFreed();
    }
}
