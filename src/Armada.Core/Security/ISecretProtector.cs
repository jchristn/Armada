namespace Armada.Core.Security
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Encrypts values the Admiral has to be able to show again, under the installation's master key.
    /// </summary>
    public interface ISecretProtector
    {
        /// <summary>
        /// Encrypt a value for one record.
        /// </summary>
        /// <param name="purpose">What the value is, for example <c>credential</c>. Each purpose has a key of its own.</param>
        /// <param name="recordId">Id of the record that holds it. The value cannot be read back for another record.</param>
        /// <param name="value">Value.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Text to store.</returns>
        /// <exception cref="MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<string> ProtectAsync(string purpose, string recordId, string value, CancellationToken token = default);

        /// <summary>
        /// Read a value back.
        /// </summary>
        /// <param name="purpose">The purpose it was encrypted for.</param>
        /// <param name="recordId">The record it was encrypted for.</param>
        /// <param name="stored">Stored text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or null when it was changed, moved to another record or encrypted under another master key.</returns>
        /// <exception cref="MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<string?> RevealAsync(string purpose, string recordId, string stored, CancellationToken token = default);

        /// <summary>
        /// A key of its own for a purpose, the same after a restart. For tokens the Admiral makes and reads itself.
        /// </summary>
        /// <param name="purpose">Purpose, different from every purpose that encrypts values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>32 bytes.</returns>
        /// <exception cref="MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<byte[]> DeriveKeyAsync(string purpose, CancellationToken token = default);
    }
}
