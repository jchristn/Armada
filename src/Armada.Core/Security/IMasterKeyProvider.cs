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

        /// <summary>
        /// The key of a fingerprint: the one values are written with now, or the one a key change is replacing.
        /// </summary>
        /// <param name="fingerprint">Fingerprint (see <see cref="MasterKeyProvider.Fingerprint"/>).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>32 bytes, or null when this installation has no such key.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key exists but cannot be read.</exception>
        Task<byte[]?> FindKeyAsync(string fingerprint, CancellationToken token = default);

        /// <summary>
        /// Whether a key change was started and not finished.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True while both keys are kept.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key exists but cannot be read.</exception>
        Task<bool> IsChangingAsync(CancellationToken token = default);

        /// <summary>
        /// Start a key change: make a new key, store it beside the old one, and write with it from now on. Both keys read until
        /// <see cref="FinishChangeAsync"/>. Starting again continues the change that is open.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key cannot be read, or its place cannot be written. Nothing has changed then.</exception>
        Task BeginChangeAsync(CancellationToken token = default);

        /// <summary>
        /// Finish a key change, after everything is encrypted under the new key: the new key takes the old one's place, and the old one is gone.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key's place cannot be written. Both keys are kept then.</exception>
        Task FinishChangeAsync(CancellationToken token = default);
    }
}
