namespace Armada.Runtimes.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Credential work a runtime did before launching an agent process that must be finished after the process exits (for
    /// example saving a Claude Code login the CLI refreshed in the macOS Keychain back to the login's file). Implementations
    /// must make <see cref="EndAsync"/> idempotent and thread safe.
    /// </summary>
    public interface IRuntimeCredentialSession
    {
        /// <summary>
        /// Finish the session after the agent process exited or failed to start. Later calls do nothing.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task EndAsync(CancellationToken token = default);
    }
}
