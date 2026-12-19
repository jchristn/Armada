namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Asks a person about a mission that waits for a change that will not land.
    /// </summary>
    public interface IDependencyQuestions
    {
        /// <summary>
        /// Ask a person, once, whether the mission may start without the change it waits for.
        /// </summary>
        /// <param name="waiting">The mission that waits.</param>
        /// <param name="reason">Why the change will not land.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the answer is to start it without the change; false while there is no answer, or another one.</returns>
        Task<bool> MayStartWithoutAsync(Mission waiting, string reason, CancellationToken token = default);
    }
}
