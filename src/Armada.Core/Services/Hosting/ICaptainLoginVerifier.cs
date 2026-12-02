namespace Armada.Core.Services.Hosting
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Verifies a captain's runtime login now (UT-01, R17-3.1). Called when a bound captain's launch ends in an auth
    /// failure or an unexplained exit; a login found signed out sends the mission back to routing instead of resuming or
    /// failing it. Thread safety: implementations must be safe to call from any thread.
    /// </summary>
    public interface ICaptainLoginVerifier
    {
        /// <summary>
        /// Probe the captain's login.
        /// </summary>
        /// <param name="captain">The captain.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login after the probe, or null when it cannot be checked (for example a host default login).</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when captain is null.</exception>
        Task<RuntimeLogin?> VerifyCaptainLoginAsync(Captain captain, CancellationToken token = default);
    }
}
