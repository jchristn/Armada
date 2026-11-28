namespace Armada.Runtimes.Interfaces
{
    using Armada.Core.Models;

    /// <summary>
    /// A runtime that can launch its captain as a runtime login. Launch sites set <see cref="Login"/> through
    /// <see cref="Armada.Runtimes.Logins.RuntimeLoginBinding"/> before calling <see cref="IAgentRuntime.StartAsync"/>.
    /// </summary>
    public interface IRuntimeLoginAware
    {
        /// <summary>
        /// The login the next launch runs as, or null for the host default login (1.5.0 behavior).
        /// </summary>
        RuntimeLogin? Login { get; set; }

        /// <summary>
        /// The harness version the last launch observed on its host (for example <c>agy --version</c> before an Antigravity
        /// Google-account session), or null when the launch did not read one.
        /// </summary>
        string? LaunchedHarnessVersion { get; }
    }
}
