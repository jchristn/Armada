namespace Armada.Server
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Logins;
    using SyslogLogging;

    /// <summary>
    /// Carries host-side runtime login work to the login's host (ML-0.14, ML-2.18): an API key is written by the local
    /// <see cref="RuntimeLoginSecretWriter"/> for a login on the Admiral host, or sent to the login's Harbor as a
    /// <c>runtimeLoginSetSecret</c> request; a deleted login's host items (the scoped Claude Keychain item) are removed
    /// locally or through a <c>runtimeLoginCleanup</c> request. An offline Harbor means its logins' keys cannot be set,
    /// never that the key lands somewhere else. The key is never logged. Thread safe.
    /// </summary>
    public sealed class RuntimeLoginHostChannel
    {
        #region Public-Members

        /// <summary>
        /// How long to wait for a Harbor's reply, in milliseconds. Default 30000, clamped to 1000..300000.
        /// </summary>
        public int HarborTimeoutMs
        {
            get => _HarborTimeoutMs;
            set => _HarborTimeoutMs = value < 1000 ? 1000 : (value > 300000 ? 300000 : value);
        }

        /// <summary>
        /// The hosted-mode policy, or null. On a hosted Admiral (2.0.0) an API key for a login of the Admiral's own host is
        /// refused and nothing is removed from the Admiral's host when such a login is deleted.
        /// </summary>
        public HostedModePolicy? Policy { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[RuntimeLoginHostChannel] ";
        private readonly HarborConnectionManager _Harbors;
        private readonly RuntimeLoginHostCleanup _LocalCleanup;
        private readonly LoggingModule _Logging;
        private int _HarborTimeoutMs = 30000;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harbors">Harbor connections.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="localCleanup">Cleanup on the Admiral host, or null for the default Keychain bridge.</param>
        /// <exception cref="ArgumentNullException">harbors or logging is null.</exception>
        public RuntimeLoginHostChannel(HarborConnectionManager harbors, LoggingModule logging, RuntimeLoginHostCleanup? localCleanup = null)
        {
            _Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _LocalCleanup = localCleanup ?? new RuntimeLoginHostCleanup();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write a login's API key on the login's host (<see cref="RuntimeLoginService.ApiKeyWriter"/>).
        /// </summary>
        /// <param name="login">The login.</param>
        /// <param name="apiKey">The key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">login or apiKey is null.</exception>
        /// <exception cref="ArgumentException">The login has no directory, or the host refused the key or the directory.</exception>
        /// <exception cref="InvalidOperationException">The login's Harbor is offline, does not support runtime logins, or
        /// did not answer.</exception>
        public async Task WriteApiKeyAsync(RuntimeLogin login, string apiKey, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (apiKey == null) throw new ArgumentNullException(nameof(apiKey));
            if (String.IsNullOrWhiteSpace(login.ConfigDirectory))
                throw new ArgumentException("Runtime login '" + login.Name + "' has no config directory on its host, so its API key has nowhere to be stored.", nameof(login));

            if (login.HarborId == null)
            {
                // A hosted Admiral (2.0.0) never writes key files on its own host.
                Policy?.EnsureAdmiralHostAllowed("Storing a runtime login's API key", "Choose the Harbor the login belongs to (HarborId).");
                try
                {
                    new RuntimeLoginSecretWriter().Write(login.Runtime, login.Id, login.ConfigDirectory!, apiKey);
                }
                catch (IOException ex)
                {
                    throw new InvalidOperationException("The API key of runtime login '" + login.Name + "' could not be written on the Admiral host: " + ex.Message, ex);
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new InvalidOperationException("The API key of runtime login '" + login.Name + "' could not be written on the Admiral host: " + ex.Message, ex);
                }
                _Logging.Info(_Header + "stored the API key of runtime login " + login.Id + " on the Admiral host");
                return;
            }

            HarborRuntimeLoginSetSecretRequest request = new HarborRuntimeLoginSetSecretRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                LoginId = login.Id,
                Runtime = login.Runtime.ToString(),
                ConfigDirectory = login.ConfigDirectory!,
                ApiKey = apiKey
            };
            HarborRuntimeLoginSetSecretResult? result = await _Harbors.SendRuntimeLoginSecretAsync(login.HarborId, request, _HarborTimeoutMs, token).ConfigureAwait(false);
            if (result == null)
                throw new InvalidOperationException("Harbor " + login.HarborId + " did not confirm the API key of runtime login '" + login.Name + "' in time; set it again once the Harbor responds.");
            if (!result.Success)
                throw new ArgumentException("Harbor " + login.HarborId + " could not store the API key of runtime login '" + login.Name + "': " + (result.Error ?? "unknown error"), nameof(apiKey));
            if (result.Warning != null) _Logging.Warn(_Header + "runtime login " + login.Id + " on Harbor " + login.HarborId + ": " + result.Warning);
            _Logging.Info(_Header + "stored the API key of runtime login " + login.Id + " on Harbor " + login.HarborId);
        }

        /// <summary>
        /// Remove what a deleted login, or an API-key login that no longer uses its key, left on its host
        /// (<see cref="RuntimeLoginService.HostCredentialRemover"/>): the API key file (and Codex's API-key auth.json) of an
        /// API-key login, or the scoped Keychain item of a Claude Code login.
        /// </summary>
        /// <param name="login">The deleted login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">login is null.</exception>
        /// <exception cref="InvalidOperationException">The host could not remove the items, or the Harbor is offline.</exception>
        public async Task RemoveHostCredentialsAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (login.Mode == Armada.Core.Enums.RuntimeLoginModeEnum.ApiKey)
            {
                await RemoveApiKeyAsync(login, token).ConfigureAwait(false);
                return;
            }

            if (login.Runtime != Armada.Core.Enums.AgentRuntimeEnum.ClaudeCode || login.Mode != Armada.Core.Enums.RuntimeLoginModeEnum.ConfigDirectory) return;

            if (login.HarborId == null)
            {
                if (Policy != null && Policy.IsHosted)
                {
                    // A hosted Admiral (2.0.0) never deletes files or Keychain items on its own host for a tenant's login.
                    _Logging.Debug(_Header + "left the Admiral host untouched for deleted runtime login " + login.Id + ": this Admiral is hosted");
                    return;
                }

                try
                {
                    await _LocalCleanup.RemoveAsync(login.Runtime, login.Mode, login.ConfigDirectory, token).ConfigureAwait(false);
                }
                catch (IOException ex)
                {
                    throw new InvalidOperationException(ex.Message, ex);
                }
                return;
            }

            HarborRuntimeLoginCleanupRequest request = new HarborRuntimeLoginCleanupRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                LoginId = login.Id,
                Runtime = login.Runtime.ToString(),
                Mode = login.Mode.ToString(),
                ConfigDirectory = login.ConfigDirectory
            };
            HarborRuntimeLoginCleanupResult? result = await _Harbors.SendRuntimeLoginCleanupAsync(login.HarborId, request, _HarborTimeoutMs, token).ConfigureAwait(false);
            if (result == null) throw new InvalidOperationException("Harbor " + login.HarborId + " did not confirm the cleanup in time.");
            if (!result.Success) throw new InvalidOperationException(result.Error ?? "unknown error");
        }

        #endregion

        #region Private-Methods

        private async Task RemoveApiKeyAsync(RuntimeLogin login, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(login.ConfigDirectory)) return;
            if (login.HarborId == null && Policy != null && Policy.IsHosted)
            {
                _Logging.Debug(_Header + "left the Admiral host untouched for the API key of runtime login " + login.Id + ": this Admiral is hosted");
                return;
            }

            if (login.HarborId == null)
            {
                try
                {
                    new RuntimeLoginSecretWriter().Write(login.Runtime, login.Id, login.ConfigDirectory!, null);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is RuntimeLoginBusyException)
                {
                    throw new InvalidOperationException("The API key of runtime login '" + login.Name + "' could not be removed on the Admiral host: " + ex.Message, ex);
                }

                _Logging.Info(_Header + "removed the API key of runtime login " + login.Id + " on the Admiral host");
                return;
            }

            HarborRuntimeLoginSetSecretRequest request = new HarborRuntimeLoginSetSecretRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                LoginId = login.Id,
                Runtime = login.Runtime.ToString(),
                ConfigDirectory = login.ConfigDirectory!,
                ApiKey = null
            };
            HarborRuntimeLoginSetSecretResult? result = await _Harbors.SendRuntimeLoginSecretAsync(login.HarborId, request, _HarborTimeoutMs, token).ConfigureAwait(false);
            if (result == null) throw new InvalidOperationException("Harbor " + login.HarborId + " did not confirm the API key removal in time.");
            if (!result.Success) throw new InvalidOperationException(result.Error ?? "unknown error");
            _Logging.Info(_Header + "removed the API key of runtime login " + login.Id + " on Harbor " + login.HarborId);
        }

        #endregion
    }
}
