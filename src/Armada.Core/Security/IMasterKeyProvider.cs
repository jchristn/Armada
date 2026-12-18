namespace Armada.Core.Security
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Holds the installation's master key.
    /// </summary>
    public interface IMasterKeyProvider
    {
        /// <summary>
        /// Where the key is kept, for messages. Never the key.
        /// </summary>
        string Location { get; }

        /// <summary>
        /// Read the key, creating it the first time. Implementations are thread safe.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>32 bytes. The caller does not change them.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key exists but cannot be read, or cannot be stored.</exception>
        Task<byte[]> GetKeyAsync(CancellationToken token = default);
    }
}
