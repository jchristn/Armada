namespace Armada.Runtimes.Logins
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Verifies a subscription login of one harness on its host, preferably with the harness's own status command (so
    /// Armada never touches an OS credential store), and maps the result to a <see cref="RuntimeLoginStatusEnum"/>.
    /// Probes never read token values into their result and never sign in or out. Implementations are thread safe.
    /// </summary>
    public interface IRuntimeLoginProbe
    {
        /// <summary>
        /// The harness this probe verifies.
        /// </summary>
        AgentRuntimeEnum Runtime { get; }

        /// <summary>
        /// Default executable name of the harness (for example <c>claude</c>).
        /// </summary>
        string DefaultExecutable { get; }

        /// <summary>
        /// Whether the result comes from a contract Armada has verified against an installed CLI (false for Cursor until
        /// ML-0.12 covers it).
        /// </summary>
        bool Verified { get; }

        /// <summary>
        /// Probe a login.
        /// </summary>
        /// <param name="context">The login's context on this host.</param>
        /// <param name="runner">Runs status commands.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was observed.</returns>
        /// <exception cref="System.ArgumentNullException">context or runner is null.</exception>
        /// <exception cref="System.OperationCanceledException">The token was cancelled.</exception>
        Task<RuntimeLoginProbeResult> ProbeAsync(RuntimeLoginProbeContext context, RuntimeLoginCommandRunner runner, CancellationToken token = default);
    }
}
