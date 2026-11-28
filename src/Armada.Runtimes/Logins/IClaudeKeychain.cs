namespace Armada.Runtimes.Logins
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The macOS Keychain operations Claude Code login synchronization needs. Production uses <see cref="SecurityKeychain"/>;
    /// tests substitute an in-memory store so the real Keychain is never touched. Values are secrets: implementations never
    /// log them and never pass them on a command line. Implementations must be thread safe.
    /// </summary>
    public interface IClaudeKeychain
    {
        /// <summary>
        /// Read a generic password item.
        /// </summary>
        /// <param name="service">Keychain service name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item's password, or null when the item does not exist.</returns>
        /// <exception cref="System.IO.IOException">The Keychain is locked, denied access or did not respond, so the item's state is unknown.</exception>
        Task<string?> ReadAsync(string service, CancellationToken token = default);

        /// <summary>
        /// Create or replace a generic password item.
        /// </summary>
        /// <param name="service">Keychain service name.</param>
        /// <param name="credential">The password to store.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="System.InvalidOperationException">The Keychain rejected or did not retain the value.</exception>
        /// <exception cref="System.IO.IOException">The Keychain did not respond.</exception>
        Task WriteAsync(string service, string credential, CancellationToken token = default);

        /// <summary>
        /// Delete a generic password item. Deleting an item that does not exist succeeds.
        /// </summary>
        /// <param name="service">Keychain service name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="System.IO.IOException">The Keychain is locked, denied access or did not respond.</exception>
        Task DeleteAsync(string service, CancellationToken token = default);
    }
}
