namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Tui.Services;
    using Armada.Core.Security;
    using Armada.Tui.Services.Credentials;

    /// <summary>
    /// Resolves which Admiral a CLI command talks to. Order: <c>--server</c> or <c>--profile</c>, then
    /// <c>ARMADA_SERVER_URL</c> (or the TUI's <c>ARMADA_URL</c>), then the active profile in the shared TUI
    /// preferences (<c>tui.json</c>), then this machine's Admiral at <c>http://127.0.0.1:&lt;admiralPort&gt;</c> with the
    /// session <c>armada login</c> stored. Profiles and their tokens are the TUI's: one store, shared by <c>armada tui</c> and the CLI.
    /// </summary>
    public class AdmiralTargetResolver
    {
        #region Public-Members

        /// <summary>
        /// Environment variable naming the Admiral URL for CLI commands and <c>armada tui</c>.
        /// </summary>
        public const string ServerUrlEnvironmentVariable = "ARMADA_SERVER_URL";

        /// <summary>
        /// The TUI's original server URL variable, also honored (after <see cref="ServerUrlEnvironmentVariable"/>).
        /// </summary>
        public const string LegacyServerUrlEnvironmentVariable = TuiPaths.ServerUrlEnvironmentVariable;

        /// <summary>
        /// Environment variable with a bearer token (shared with the TUI).
        /// </summary>
        public const string TokenEnvironmentVariable = TuiPaths.TokenEnvironmentVariable;

        /// <summary>
        /// Reserved profile name meaning this machine's Admiral.
        /// </summary>
        public const string LocalProfileName = "local";

        #endregion

        #region Private-Members

        private readonly Func<string, string?> _Environment;
        private readonly PreferencesService _Preferences;
        private readonly ICredentialStore _Credentials;
        private readonly int _LocalPort;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="environment">Environment variable lookup.</param>
        /// <param name="preferences">Loaded TUI preferences (profiles).</param>
        /// <param name="credentials">Credential store holding profile tokens.</param>
        /// <param name="localPort">The local Admiral's admiralPort.</param>
        public AdmiralTargetResolver(Func<string, string?> environment, PreferencesService preferences, ICredentialStore credentials, int localPort)
        {
            _Environment = environment ?? throw new ArgumentNullException(nameof(environment));
            _Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
            _Credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
            _LocalPort = localPort;
        }

        /// <summary>
        /// Create a resolver for this process: real environment, the TUI preferences file, and the TUI credential store.
        /// </summary>
        /// <param name="localPort">Local admiralPort.</param>
        /// <returns>Resolver.</returns>
        public static AdmiralTargetResolver CreateDefault(int localPort)
        {
            PreferencesService prefs = new PreferencesService();
            prefs.Load();
            return new AdmiralTargetResolver(Environment.GetEnvironmentVariable, prefs, CredentialStoreFactory.Create(), localPort);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The local Admiral's base URL. Watson binds the default "localhost" host to IPv4 loopback; 127.0.0.1 avoids a
        /// slow IPv6 localhost fallback.
        /// </summary>
        /// <param name="port">admiralPort.</param>
        /// <returns>URL.</returns>
        public static string LocalBaseUrl(int port)
        {
            return "http://127.0.0.1:" + port;
        }

        /// <summary>
        /// Validate and normalize an Admiral URL: absolute http or https, no query or fragment, no trailing slash.
        /// </summary>
        /// <param name="value">URL.</param>
        /// <param name="origin">Where it came from, for the message (for example <c>--server</c>).</param>
        /// <returns>Normalized URL.</returns>
        /// <exception cref="AdmiralTargetException">InvalidServerUrl.</exception>
        public static string NormalizeServerUrl(string? value, string origin)
        {
            string trimmed = (value ?? String.Empty).Trim();
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || String.IsNullOrEmpty(uri.Host)
                || !String.IsNullOrEmpty(uri.Query)
                || !String.IsNullOrEmpty(uri.Fragment))
            {
                throw new AdmiralTargetException(
                    AdmiralTargetErrorEnum.InvalidServerUrl,
                    "Invalid Admiral URL '" + trimmed + "' (" + origin + "): use an absolute http:// or https:// URL such as https://armada.example.com or http://10.0.0.5:7890.");
            }

            return trimmed.TrimEnd('/');
        }

        /// <summary>
        /// Whether a profile is the auto-created one that follows the local Admiral (same rule as the TUI).
        /// </summary>
        /// <param name="profile">Profile.</param>
        /// <returns>True when it follows the local Admiral.</returns>
        public static bool FollowsLocalAdmiral(ServerProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            bool follows = profile.FollowsLocalAdmiral ?? String.Equals(profile.Name, "default", StringComparison.OrdinalIgnoreCase);
            return follows && LocalAdmiralDefaults.IsLoopback(profile.Url);
        }

        /// <summary>
        /// Resolve the target.
        /// </summary>
        /// <param name="request">Command-line options.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Target.</returns>
        /// <exception cref="AdmiralTargetException">InvalidServerUrl, UnknownProfile, or ConflictingOptions.</exception>
        public async Task<AdmiralTarget> ResolveAsync(AdmiralTargetRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            string? flagServer = Clean(request.Server);
            string? flagProfile = Clean(request.Profile);
            string? flagToken = Clean(request.Token);
            string? envToken = Clean(_Environment(TokenEnvironmentVariable));

            if (flagServer != null && flagProfile != null)
                throw new AdmiralTargetException(AdmiralTargetErrorEnum.ConflictingOptions, "Use either --server or --profile, not both.");

            if (flagServer != null)
            {
                string url = NormalizeServerUrl(flagServer, "--server");
                return Tag(await BuildExplicitAsync(url, AdmiralTargetSourceEnum.Flag, FindByUrl(url), flagToken, envToken, token).ConfigureAwait(false), "--server");
            }

            if (flagProfile != null)
            {
                if (String.Equals(flagProfile, LocalProfileName, StringComparison.OrdinalIgnoreCase)) return Tag(await LocalAsync(AdmiralTargetSourceEnum.Flag, flagToken, envToken, token).ConfigureAwait(false), "--profile");
                ServerProfile? named = _Preferences.FindProfile(flagProfile);
                if (named == null)
                    throw new AdmiralTargetException(AdmiralTargetErrorEnum.UnknownProfile, "No profile named '" + flagProfile + "'. List profiles with 'armada profile list' or add one with 'armada profile add " + flagProfile + " --server <url>'.");
                if (FollowsLocalAdmiral(named)) return Tag(await LocalAsync(AdmiralTargetSourceEnum.Flag, flagToken, envToken, token).ConfigureAwait(false), "--profile");
                return Tag(await BuildExplicitAsync(named.Url, AdmiralTargetSourceEnum.Flag, named, flagToken, envToken, token).ConfigureAwait(false), "--profile");
            }

            string? envServer = Clean(_Environment(ServerUrlEnvironmentVariable));
            string envName = ServerUrlEnvironmentVariable;
            if (envServer == null)
            {
                envServer = Clean(_Environment(LegacyServerUrlEnvironmentVariable));
                envName = LegacyServerUrlEnvironmentVariable;
            }

            if (envServer != null)
            {
                string url = NormalizeServerUrl(envServer, envName);
                return Tag(await BuildExplicitAsync(url, AdmiralTargetSourceEnum.Environment, FindByUrl(url), flagToken, envToken, token).ConfigureAwait(false), envName);
            }

            ServerProfile? active = _Preferences.FindProfile(_Preferences.Current.ActiveProfile);
            if (active != null && !FollowsLocalAdmiral(active))
            {
                string url = NormalizeServerUrl(active.Url, "profile '" + active.Name + "'");
                return await BuildExplicitAsync(url, AdmiralTargetSourceEnum.Profile, active, flagToken, envToken, token).ConfigureAwait(false);
            }

            return await LocalAsync(AdmiralTargetSourceEnum.LocalDefault, flagToken, envToken, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<AdmiralTarget> LocalAsync(AdmiralTargetSourceEnum source, string? flagToken, string? envToken, CancellationToken token)
        {
            string url = LocalBaseUrl(_LocalPort);
            AdmiralTarget target = await WithCredentialAsync(url, source, null, true, LocalCredentialKey(), flagToken, envToken, token).ConfigureAwait(false);
            target.MayStartServer = true;
            return target;
        }

        private async Task<AdmiralTarget> BuildExplicitAsync(string url, AdmiralTargetSourceEnum source, ServerProfile? profile, string? flagToken, string? envToken, CancellationToken token)
        {
            bool isLocal = IsLocalAdmiralUrl(url);
            string? key = profile != null ? SessionService.CredentialKey(profile) : isLocal ? LocalCredentialKey() : null;
            return await WithCredentialAsync(url, source, profile?.Name, isLocal, key, flagToken, envToken, token).ConfigureAwait(false);
        }

        private async Task<AdmiralTarget> WithCredentialAsync(string url, AdmiralTargetSourceEnum source, string? profileName, bool isLocal, string? key, string? flagToken, string? envToken, CancellationToken token)
        {
            if (flagToken != null) return new AdmiralTarget(url, source, profileName, isLocal, flagToken, key, AdmiralCredentialSourceEnum.Flag);
            if (envToken != null) return new AdmiralTarget(url, source, profileName, isLocal, envToken, key, AdmiralCredentialSourceEnum.Environment);
            string? stored = key == null ? null : Clean(await _Credentials.GetAsync(key, token).ConfigureAwait(false));
            return new AdmiralTarget(url, source, profileName, isLocal, stored, key, stored == null ? AdmiralCredentialSourceEnum.None : AdmiralCredentialSourceEnum.ProfileStore);
        }

        /// <summary>
        /// The local Admiral's key is the one armada tui uses for its local profile, so both share one sign-in.
        /// </summary>
        private string LocalCredentialKey()
        {
            string name = "default";
            foreach (ServerProfile profile in _Preferences.Current.Profiles)
            {
                if (!FollowsLocalAdmiral(profile)) continue;
                name = profile.Name;
                break;
            }

            return SessionService.CredentialKey(new ServerProfile { Name = name, Url = LocalBaseUrl(_LocalPort) });
        }

        private static AdmiralTarget Tag(AdmiralTarget target, string detail)
        {
            target.SourceDetail = detail;
            return target;
        }

        private bool IsLocalAdmiralUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return false;
            return uri.Scheme == Uri.UriSchemeHttp && AdmiralTarget.IsLoopbackHost(uri.Host) && uri.Port == _LocalPort;
        }

        private ServerProfile? FindByUrl(string url)
        {
            foreach (ServerProfile p in _Preferences.Current.Profiles)
            {
                if (String.Equals((p.Url ?? String.Empty).Trim().TrimEnd('/'), url, StringComparison.OrdinalIgnoreCase)) return p;
            }

            return null;
        }

        private static string? Clean(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
