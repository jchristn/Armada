namespace Armada.Runtimes.Logins
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;

    /// <summary>
    /// Removes what a deleted runtime login left on this host outside its directory: the scoped macOS Keychain item of a
    /// Claude Code subscription login (<see cref="ClaudeKeychainBridge.DeleteScopedAsync"/>). The default login, other
    /// logins and the login directory are never touched. A no-op for every other runtime and off macOS. Runs on the
    /// Admiral for Admiral-host logins and on a Harbor for its own (<c>runtimeLoginCleanup</c>). Thread safe.
    /// </summary>
    public sealed class RuntimeLoginHostCleanup
    {
        #region Public-Members

        /// <summary>
        /// The Keychain bridge. Default <see cref="ClaudeKeychainBridge.Default"/>.
        /// </summary>
        public ClaudeKeychainBridge Bridge { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="bridge">The Keychain bridge, or null for <see cref="ClaudeKeychainBridge.Default"/>.</param>
        public RuntimeLoginHostCleanup(ClaudeKeychainBridge? bridge = null)
        {
            Bridge = bridge ?? ClaudeKeychainBridge.Default;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Remove a deleted login's host items.
        /// </summary>
        /// <param name="runtime">The login's runtime.</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="configDirectory">The login directory as written on this host, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when an item was looked for (a Claude Code subscription login with a directory on a Keychain host).</returns>
        /// <exception cref="System.IO.IOException">The Keychain item could not be deleted.</exception>
        public async Task<bool> RemoveAsync(AgentRuntimeEnum runtime, RuntimeLoginModeEnum mode, string? configDirectory, CancellationToken token = default)
        {
            if (runtime != AgentRuntimeEnum.ClaudeCode || mode != RuntimeLoginModeEnum.ConfigDirectory || !Bridge.Enabled) return false;
            string? directory = RuntimeLoginDirectory.Resolve(configDirectory);
            if (directory == null) return false;
            await Bridge.DeleteScopedAsync(directory, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Handle a Harbor <c>runtimeLoginCleanup</c> request on this host, turning every failure into a result.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result to send back.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public async Task<HarborRuntimeLoginCleanupResult> HandleAsync(HarborRuntimeLoginCleanupRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            HarborRuntimeLoginCleanupResult result = new HarborRuntimeLoginCleanupResult { RequestId = request.RequestId, CorrelationId = request.CorrelationId };
            if (!Enum.TryParse<AgentRuntimeEnum>(request.Runtime, true, out AgentRuntimeEnum runtime) || !Enum.TryParse<RuntimeLoginModeEnum>(request.Mode, true, out RuntimeLoginModeEnum mode))
            {
                result.Error = "Unknown runtime '" + request.Runtime + "' or mode '" + request.Mode + "'.";
                return result;
            }

            try
            {
                await RemoveAsync(runtime, mode, request.ConfigDirectory, token).ConfigureAwait(false);
                result.Success = true;
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is InvalidOperationException)
            {
                result.Error = ex.Message;
            }

            return result;
        }

        #endregion
    }
}
