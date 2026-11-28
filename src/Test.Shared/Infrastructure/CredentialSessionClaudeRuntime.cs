namespace Test.Shared.Infrastructure
{
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Runtimes.Logins;
    using SyslogLogging;

    /// <summary>
    /// A Claude Code runtime that exposes its launch credential hook, so tests can drive the Keychain bridge wiring without
    /// starting a process.
    /// </summary>
    public sealed class CredentialSessionClaudeRuntime : ClaudeCodeRuntime
    {
        /// <summary>Instantiate.</summary>
        /// <param name="logging">Logging module.</param>
        public CredentialSessionClaudeRuntime(LoggingModule logging) : base(logging)
        {
        }

        /// <summary>Run the launch credential hook.</summary>
        /// <param name="startInfo">Launch start info.</param>
        /// <param name="captain">Captain, or null.</param>
        /// <param name="loginPlan">The launch's login plan.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The session, or null.</returns>
        public Task<IRuntimeCredentialSession?> BeginAsync(ProcessStartInfo startInfo, Captain? captain, RuntimeLoginLaunchPlan loginPlan, CancellationToken token = default)
        {
            return BeginCredentialSessionAsync(startInfo, captain, loginPlan, token);
        }
    }
}
