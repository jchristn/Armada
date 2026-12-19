namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Holds or closes a message thread that a guard stopped. The message service (AG-7.5) implements it; without one the guard
    /// refuses the next exchange itself.
    /// </summary>
    public interface IGuardThreads
    {
        /// <summary>
        /// Hold or close a thread.
        /// </summary>
        /// <param name="threadId">Thread id.</param>
        /// <param name="trip">The trip. Its action says which: FreezeThread or CloseThread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task StopAsync(string threadId, GuardEvent trip, CancellationToken token = default);
    }
}
