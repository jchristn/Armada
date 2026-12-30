namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;

    /// <summary>
    /// Tells a Harbor to remove a value from what its runs print, before one of them fetches the value from the Admiral.
    /// </summary>
    public interface IHarborSecretWatch
    {
        /// <summary>
        /// Make a Harbor watch for a value that the Admiral holds and the grant lets go there.
        /// </summary>
        /// <param name="harborId">Harbor.</param>
        /// <param name="secret">The secret with its value.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when the Harbor watches for it, else why it does not.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an argument is null.</exception>
        Task<string?> WatchAsync(string harborId, HarborSecret secret, CancellationToken token = default);
    }
}
