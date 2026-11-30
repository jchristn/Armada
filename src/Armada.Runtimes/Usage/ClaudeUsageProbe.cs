namespace Armada.Runtimes.Usage
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// Read-only Claude account quota on the credential host. No model request. A host default capture reads the host
    /// user's sign-in and never refreshes it. A capture for a runtime login reads only that login's directory (the fresher of
    /// its scoped Keychain item and <c>.credentials.json</c>), namespaces the account key by the login, and, when a renewer
    /// is configured, renews an idle sign-in that is due (or that the usage endpoint rejected) before reading, under the
    /// login's exclusive lease.
    /// </summary>
    public class ClaudeUsageProbe : IUsageProbe
    {
        /// <summary>Compatibility code for an unavailable active source.</summary>
        public const string UnverifiedCode = "ClaudeQuotaUnavailable";

        /// <summary>
        /// Claude's OAuth usage endpoint. Default <c>https://api.anthropic.com/api/oauth/usage</c>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Uri UsageEndpoint
        {
            get => _UsageEndpoint;
            set => _UsageEndpoint = value ?? throw new ArgumentNullException(nameof(UsageEndpoint));
        }

        private readonly UsageAccountResolver? _Accounts;
        private readonly HttpClient _Client;
        private readonly Func<CancellationToken, Task<UsageProbeCredential>>? _Credential;
        private readonly IClaudeKeychain? _Keychain;
        private readonly ClaudeLoginRenewer? _Renewer;
        private readonly RuntimeLoginLeases? _Leases;
        private Uri _UsageEndpoint = new Uri("https://api.anthropic.com/api/oauth/usage");

        /// <summary>Create a host-local probe. An injected client supports deterministic transport tests.</summary>
        /// <param name="accounts">Host-local account resolver.</param>
        /// <param name="client">HTTP client, or null for a shared client without redirects.</param>
        /// <param name="credential">Credential override for host default captures (tests), or null to read the host.</param>
        /// <param name="keychain">The macOS Keychain, or null for the user's Keychain on macOS and none elsewhere.</param>
        /// <param name="renewer">Idle sign-in renewer for runtime logins, or null to never renew.</param>
        /// <param name="leases">This host's login leases; a login's usage read holds a shared lease. Null takes none.</param>
        public ClaudeUsageProbe(UsageAccountResolver? accounts = null, HttpClient? client = null, Func<CancellationToken, Task<UsageProbeCredential>>? credential = null,
            IClaudeKeychain? keychain = null, ClaudeLoginRenewer? renewer = null, RuntimeLoginLeases? leases = null)
        {
            _Accounts = accounts;
            _Credential = credential;
            _Client = client ?? _DefaultClient;
            _Keychain = keychain ?? (OperatingSystem.IsMacOS() ? ClaudeKeychainBridge.Default.Keychain : null);
            _Renewer = renewer;
            _Leases = leases;
        }

        private static readonly HttpClient _DefaultClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(10) };

        /// <inheritdoc />
        public async Task<UsageProbeResult> CaptureAsync(UsageProbeHost host, CancellationToken token = default)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (host.LoginId != null) return await CaptureLoginAsync(host, token).ConfigureAwait(false);
            if (_Credential == null && (!String.IsNullOrEmpty(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")) || !String.IsNullOrEmpty(Environment.GetEnvironmentVariable("ANTHROPIC_AUTH_TOKEN")) || Environment.GetEnvironmentVariable("CLAUDE_CODE_USE_BEDROCK") == "1" || Environment.GetEnvironmentVariable("CLAUDE_CODE_USE_VERTEX") == "1"))
                return UsageProbeResult.Unsupported("ApiKeyMode", "subscription limits are unavailable for the configured API provider mode");
            if (String.IsNullOrEmpty(host.HostId) || String.IsNullOrEmpty(host.TenantId)) return UsageProbeResult.Failed("InvalidProbeContext");
            if (_Credential == null)
            {
                UsageCliSettings? selection = await UsageCredentialReader.ReadFileAsync<UsageCliSettings>(Path.Combine(UsageCredentialReader.ClaudeDirectory, "settings.json"), token).ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(selection?.ApiKeyHelper))
                    return UsageProbeResult.Unsupported("ApiKeyMode", "the CLI authentication selection does not use the subscription account; no OAuth quota read is made");
            }
            if (_Accounts == null) return UsageProbeResult.Failed("IdentityUnavailable");
            UsageProbeCredential credential = _Credential == null ? await ReadCredentialAsync(null, null, token).ConfigureAwait(false) : await _Credential(token).ConfigureAwait(false);
            string? accessToken = credential.AccessToken;
            string? identity = credential.AccountIdentity;
            if (String.IsNullOrWhiteSpace(accessToken)) return UsageProbeResult.AuthMissing("CredentialUnavailable", "sign in to Claude on the named credential host");
            string? account = _Accounts?.DeriveAccountKey(host.TenantId, host.Runtime, identity, credential.Profile);
            if (account == null) return UsageProbeResult.Failed("IdentityUnavailable");
            try
            {
                UsageProbeResult result = await QueryAsync(accessToken, account, null, token).ConfigureAwait(false);
                if (result.Status == UsageSnapshotStatusEnum.Ok || result.RetryAfterUtc.HasValue || result.ErrorCode == "ProviderThrottled" || !host.AllowPty) return result;
                UsageProbeResult fallback = await new InteractiveUsageReader().CaptureAsync(host, account, token).ConfigureAwait(false);
                return fallback.Status == UsageSnapshotStatusEnum.Ok ? fallback : result;
            }
            catch (HttpRequestException)
            {
                return host.AllowPty ? await new InteractiveUsageReader().CaptureAsync(host, account, token).ConfigureAwait(false) : UsageProbeResult.Failed("UsageEndpointUnavailable");
            }
        }

        private async Task<UsageProbeResult> CaptureLoginAsync(UsageProbeHost host, CancellationToken token)
        {
            string loginId = host.LoginId!;
            if (host.LoginMode == RuntimeLoginModeEnum.ApiKey)
                return UsageProbeResult.Unsupported("ApiKeyMode", "an API-key login has no subscription windows; its usage is reported as token and cost totals");
            if (String.IsNullOrEmpty(host.HostId) || String.IsNullOrEmpty(host.TenantId)) return UsageProbeResult.Failed("InvalidProbeContext");
            if (_Accounts == null) return UsageProbeResult.Failed("IdentityUnavailable");

            // The login's directory is resolved here, on its own host. A host default login reads the default location.
            string? directory = RuntimeLoginDirectory.Resolve(host.ConfigDirectory);
            if (host.LoginMode != RuntimeLoginModeEnum.HostDefault && directory == null)
                return UsageProbeResult.AuthMissing("CredentialUnavailable", "the login has no config directory on its host yet; sign in first");
            // A usage refresh or renewal never creates a login directory; a missing one is reported, not recreated.
            if (host.LoginMode != RuntimeLoginModeEnum.HostDefault && !Directory.Exists(directory))
                return UsageProbeResult.AuthMissing("CredentialUnavailable", "the login directory was not found on its host (directory not found); sign in again or restore it");
            UsageCliSettings? selection = await UsageCredentialReader.ReadFileAsync<UsageCliSettings>(Path.Combine(UsageCredentialReader.ClaudeDirectoryFor(directory), "settings.json"), token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(selection?.ApiKeyHelper))
                return UsageProbeResult.Unsupported("ApiKeyMode", "the login's CLI authentication selection does not use the subscription account; no OAuth quota read is made");

            bool renewable = host.RenewalEnabled && _Renewer != null && directory != null && host.LoginMode != RuntimeLoginModeEnum.HostDefault;
            RuntimeLoginRenewalReport? renewal = null;
            if (renewable)
            {
                ClaudeStoredLogin? before = await UsageCredentialReader.ClaudeAsync(directory, _Keychain, token).ConfigureAwait(false);
                if (_Renewer!.IsDue(before, host.RenewalLeadMinutes))
                    renewal = await _Renewer.RenewIfDueAsync(loginId, directory!, host.RenewalLeadMinutes, null, token).ConfigureAwait(false);
            }

            UsageProbeCredential credential = await ReadCredentialAsync(directory, loginId, token).ConfigureAwait(false);
            UsageProbeResult result = await QueryLoginAsync(host, loginId, credential, token).ConfigureAwait(false);
            if (renewable && credential.RejectedFreshness.HasValue && (renewal == null || renewal.Outcome != RuntimeLoginRenewalOutcomeEnum.Renewed))
            {
                // Rejected before its recorded expiry (another session may have rotated it): renew once and read again.
                renewal = await _Renewer!.RenewIfDueAsync(loginId, directory!, host.RenewalLeadMinutes, credential.RejectedFreshness, token).ConfigureAwait(false);
                if (renewal.Outcome == RuntimeLoginRenewalOutcomeEnum.Renewed || renewal.Outcome == RuntimeLoginRenewalOutcomeEnum.NotNeeded)
                {
                    UsageProbeCredential renewed = await ReadCredentialAsync(directory, loginId, token).ConfigureAwait(false);
                    if (!String.Equals(renewed.AccessToken, credential.AccessToken, StringComparison.Ordinal))
                        result = await QueryLoginAsync(host, loginId, renewed, token).ConfigureAwait(false);
                }
            }

            if (renewable)
            {
                if (renewal == null)
                {
                    ClaudeStoredLogin? after = await UsageCredentialReader.ClaudeAsync(directory, _Keychain, token).ConfigureAwait(false);
                    // The sign-in's end, not the access token's: that one is hours away and renewed in the background.
                    DateTime? expires = ClaudeCredentialStore.SignInEndOf(after?.Document);
                    renewal = RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.NotNeeded, DateTime.UtcNow, expires);
                }

                result.LoginRenewal = renewal;
            }

            return result;
        }

        private async Task<UsageProbeResult> QueryLoginAsync(UsageProbeHost host, string loginId, UsageProbeCredential credential, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(credential.AccessToken)) return UsageProbeResult.AuthMissing("CredentialUnavailable", "sign in to this Claude login on its host");
            string? account = _Accounts!.DeriveAccountKey(host.TenantId, host.Runtime, credential.AccountIdentity ?? ("login:" + loginId), loginId);
            if (account == null) return UsageProbeResult.Failed("IdentityUnavailable");
            IDisposable? lease = _Leases == null ? null : await _Leases.AcquireSharedAsync(loginId, token).ConfigureAwait(false);
            try
            {
                UsageEndpointReply reply = new UsageEndpointReply();
                UsageProbeResult result = await QueryAsync(credential.AccessToken, account, reply, token).ConfigureAwait(false);
                if (reply.StatusCode == 401) credential.RejectedFreshness = credential.Freshness ?? 0;
                return result;
            }
            catch (HttpRequestException)
            {
                // The interactive fallback would run under this process's environment, not the login's: never used for a login.
                return UsageProbeResult.Failed("UsageEndpointUnavailable");
            }
            finally
            {
                lease?.Dispose();
            }
        }

        private async Task<UsageProbeResult> QueryAsync(string accessToken, string account, UsageEndpointReply? reply, CancellationToken token)
        {
            UsageProbeResult result = new UsageProbeResult { AccountKey = account, Provider = "anthropic", Source = UsageCaptureSourceEnum.OAuthEndpoint };
            string? json = await UsageEndpointReader.ReadAsync(_Client, _UsageEndpoint, accessToken, null, result, token, reply).ConfigureAwait(false);
            if (json != null) result = UsageQuotaParsers.Claude(json, DateTime.UtcNow);
            result.AccountKey = account;
            result.Provider = "anthropic";
            return result;
        }

        private async Task<UsageProbeCredential> ReadCredentialAsync(string? directory, string? loginId, CancellationToken token)
        {
            string root = UsageCredentialReader.ClaudeDirectoryFor(directory);
            ClaudeStoredLogin? stored = await UsageCredentialReader.ClaudeAsync(directory, _Keychain, token).ConfigureAwait(false);
            string? accessToken = stored?.Document.ClaudeAiOauth?.AccessToken;
            UsageOAuthCredentials? profile = await UsageCredentialReader.ReadAsync(Path.Combine(root, ".claude.json"), token, 8 * 1024 * 1024).ConfigureAwait(false);
            // Only the host default login may fall back to the home directory's profile; a login reads its own directory only.
            if (profile == null && loginId == null && String.IsNullOrEmpty(Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR")))
                profile = await UsageCredentialReader.ReadAsync(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude.json"), token, 8 * 1024 * 1024).ConfigureAwait(false);
            string? identity = String.IsNullOrWhiteSpace(profile?.OauthAccount?.AccountUuid) ? null : profile.OauthAccount.AccountUuid + "|organization=" + (profile.OauthAccount.OrganizationUuid ?? String.Empty);
            return new UsageProbeCredential
            {
                AccessToken = accessToken,
                AccountIdentity = identity,
                Profile = loginId ?? UsageCredentialReader.ClaudeDirectory,
                Freshness = stored?.Freshness
            };
        }
    }
}
