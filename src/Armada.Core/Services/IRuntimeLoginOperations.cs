namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Host-side operations on runtime logins: verification, sign-in guidance, discovery, adoption and import. Each runs on
    /// the login's host (the Admiral host, or its Harbor over the Harbor link). Tenant scoping is applied by the caller's
    /// tenant id. Implementations are thread safe.
    /// </summary>
    public interface IRuntimeLoginOperations
    {
        /// <summary>
        /// Probe a login on its host now and record the observation.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for an administrator.</param>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login with its updated status.</returns>
        /// <exception cref="KeyNotFoundException">The login does not exist in the tenant.</exception>
        Task<RuntimeLogin> VerifyAsync(string? tenantId, string loginId, CancellationToken token = default);

        /// <summary>
        /// Build the sign-in commands for a login on its host, creating its managed directory when needed.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for an administrator.</param>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sign-in guidance.</returns>
        /// <exception cref="KeyNotFoundException">The login does not exist in the tenant.</exception>
        Task<RuntimeLoginSignIn> GetSignInAsync(string? tenantId, string loginId, CancellationToken token = default);

        /// <summary>
        /// List login locations on a host that Armada does not track yet.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for an administrator.</param>
        /// <param name="harborId">Harbor to inspect, or null for the Admiral host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Candidates, possibly empty.</returns>
        Task<List<RuntimeLoginCandidate>> DiscoverAsync(string? tenantId, string? harborId, CancellationToken token = default);

        /// <summary>
        /// Create a tracked login from a discovered candidate and verify it.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for an administrator.</param>
        /// <param name="request">Adoption request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The new login.</returns>
        /// <exception cref="System.ArgumentException">The request is invalid.</exception>
        Task<RuntimeLogin> AdoptAsync(string? tenantId, RuntimeLoginAdoptRequest request, CancellationToken token = default);

        /// <summary>
        /// Copy a credential into a login's directory on its host, never moving or editing the source, then verify.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for an administrator.</param>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="request">Import request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login with its updated status.</returns>
        /// <exception cref="KeyNotFoundException">The login does not exist in the tenant.</exception>
        /// <exception cref="RuntimeLoginBusyException">A mission on the login is running.</exception>
        Task<RuntimeLogin> ImportAsync(string? tenantId, string loginId, RuntimeLoginImportRequest request, CancellationToken token = default);

        /// <summary>
        /// Open a terminal on the login's host that runs its sign-in command, creating its directory when needed. The
        /// default implementation refuses, for implementations that cannot open terminals.
        /// </summary>
        /// <param name="tenantId">Caller's tenant, or null for an administrator.</param>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether a terminal opened, and the command to run by hand when it did not.</returns>
        /// <exception cref="KeyNotFoundException">The login does not exist in the tenant.</exception>
        /// <exception cref="System.NotSupportedException">The login's host cannot open a sign-in terminal.</exception>
        Task<RuntimeLoginTerminalResult> OpenTerminalAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            return Task.FromException<RuntimeLoginTerminalResult>(new System.NotSupportedException("This Admiral cannot open sign-in terminals for runtime logins."));
        }
    }
}
