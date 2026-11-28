namespace Armada.Runtimes.Logins
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Interfaces;

    /// <summary>
    /// Binds a captain's runtime login to a runtime before launch. Every <c>runtime.StartAsync</c> call site calls one of
    /// these methods first (enforced by the <c>Services.SourceGuards</c> suite), so missions, chat turns, planning,
    /// refinement, context builds, prompt runs, model validation and model probes all run as the captain's login.
    /// Thread safe (stateless).
    /// </summary>
    public static class RuntimeLoginBinding
    {
        #region Public-Methods

        /// <summary>
        /// Resolve a captain's login and set it on the runtime. A captain with no login (or a resolver that resolves none)
        /// clears the runtime's login, so the launch runs exactly as in 1.5.0.
        /// </summary>
        /// <param name="runtime">The runtime about to launch.</param>
        /// <param name="captain">The captain, or null for a launch that is not a captain's.</param>
        /// <param name="resolver">The resolver, or null for none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The bound login, or null.</returns>
        /// <exception cref="ArgumentNullException">runtime is null.</exception>
        /// <exception cref="RuntimeLoginUnavailableException">The login is for another runtime or host, or the runtime cannot
        /// run as a login.</exception>
        public static async Task<RuntimeLogin?> BindAsync(IAgentRuntime runtime, Captain? captain, IRuntimeLoginResolver? resolver, CancellationToken token = default)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            token.ThrowIfCancellationRequested();

            RuntimeLogin? login = null;
            if (captain != null && resolver != null)
                login = await resolver.ResolveAsync(captain, token).ConfigureAwait(false);

            Bind(runtime, captain, login);
            return login;
        }

        /// <summary>
        /// Set an already resolved login on a runtime, checking it matches the captain's runtime and the launch host.
        /// </summary>
        /// <param name="runtime">The runtime about to launch.</param>
        /// <param name="captain">The captain, or null.</param>
        /// <param name="login">The login, or null to clear.</param>
        /// <exception cref="ArgumentNullException">runtime is null.</exception>
        /// <exception cref="RuntimeLoginUnavailableException">The login does not match the captain or host, or the runtime
        /// cannot run as a login.</exception>
        public static void Bind(IAgentRuntime runtime, Captain? captain, RuntimeLogin? login)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            IRuntimeLoginAware? aware = runtime as IRuntimeLoginAware;
            if (login == null)
            {
                if (aware != null) aware.Login = null;
                return;
            }

            AgentRuntimeEnum runtimeType = captain?.Runtime ?? login.Runtime;
            if (captain != null && login.Runtime != captain.Runtime)
                throw new RuntimeLoginUnavailableException(captain.Runtime, login.Id, "Runtime login " + login.Id + " is a " + login.Runtime + " login and cannot launch " + captain.Runtime + " captain " + captain.Id + ".");

            string? launchHarbor = runtime is RemoteAgentRuntime remote ? remote.HarborId : null;
            if (!String.Equals(login.HarborId, launchHarbor, StringComparison.Ordinal))
            {
                string loginHost = login.HarborId == null ? "the Admiral host" : "Harbor " + login.HarborId;
                string launchHost = launchHarbor == null ? "the Admiral host" : "Harbor " + launchHarbor;
                throw new RuntimeLoginUnavailableException(runtimeType, login.Id, "Runtime login " + login.Id + " lives on " + loginHost + " but this launch runs on " + launchHost + ". A captain runs only on its login's host.");
            }

            if (aware == null)
            {
                if (login.Mode == RuntimeLoginModeEnum.HostDefault) return;
                throw new RuntimeLoginUnavailableException(runtimeType, login.Id, runtimeType + " launches cannot run as a runtime login.");
            }

            aware.Login = login;
        }

        /// <summary>
        /// On a Harbor, set the login a launch request carries on the runtime that will run it. The request's directory is
        /// resolved and validated on this host when the runtime starts.
        /// </summary>
        /// <param name="runtime">The runtime about to launch.</param>
        /// <param name="request">The launch request.</param>
        /// <param name="runtimeType">The request's runtime.</param>
        /// <returns>The login built from the request, or null when it carries none.</returns>
        /// <exception cref="ArgumentNullException">runtime or request is null.</exception>
        /// <exception cref="RuntimeLoginUnavailableException">The request's login mode is unknown, or the runtime cannot run as
        /// a login.</exception>
        public static RuntimeLogin? BindHarborRequest(IAgentRuntime runtime, HarborLaunchRequest request, AgentRuntimeEnum runtimeType)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            if (request == null) throw new ArgumentNullException(nameof(request));
            IRuntimeLoginAware? aware = runtime as IRuntimeLoginAware;
            if (String.IsNullOrWhiteSpace(request.LoginId))
            {
                if (aware != null) aware.Login = null;
                return null;
            }

            RuntimeLoginModeEnum? mode = request.LoginModeType;
            if (mode == null)
                throw new RuntimeLoginUnavailableException(runtimeType, request.LoginId, "The launch names runtime login " + request.LoginId + " with an unknown mode '" + request.LoginMode + "'. Update this Harbor.");

            RuntimeLogin login = new RuntimeLogin
            {
                Id = request.LoginId!,
                Runtime = runtimeType,
                Mode = mode.Value,
                ConfigDirectory = request.LoginConfigDirectory
            };

            if (aware == null)
            {
                if (mode.Value == RuntimeLoginModeEnum.HostDefault) return login;
                throw new RuntimeLoginUnavailableException(runtimeType, login.Id, runtimeType + " launches cannot run as a runtime login.");
            }

            aware.Login = login;
            return login;
        }

        #endregion
    }
}
