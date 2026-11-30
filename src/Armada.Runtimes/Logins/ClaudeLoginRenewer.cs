namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Renews an idle Claude Code subscription sign-in on the login's host the way Claude Code does, so usage measurement
    /// keeps working while no mission uses the login. Refresh tokens rotate, so renewal runs only while this host holds the
    /// login's exclusive lease (<see cref="RuntimeLoginLeases.TryAcquireExclusive"/>): a running mission holds a shared lease
    /// and owns its tokens. Under the lease (and the bridge's preparation lock) the freshest saved login is re-read, and
    /// nothing is sent when another process already renewed it. The new login is written to <c>.credentials.json</c> first
    /// and then to the scoped Keychain item; a later launch restores the file over an older Keychain copy if the second
    /// write fails. The request shape (JSON body with <c>grant_type</c>, <c>refresh_token</c>, <c>client_id</c> and
    /// <c>scope</c> to <see cref="Endpoint"/>) is pinned to Claude Code 2.1.332. Token material is never logged or returned.
    /// Thread safe.
    /// </summary>
    public class ClaudeLoginRenewer
    {
        #region Public-Members

        /// <summary>
        /// Claude Code's OAuth token endpoint. Default <c>https://platform.claude.com/v1/oauth/token</c> (Claude Code 2.1.332).
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Uri Endpoint
        {
            get => _Endpoint;
            set => _Endpoint = value ?? throw new ArgumentNullException(nameof(Endpoint));
        }

        /// <summary>
        /// OAuth client used when the saved login records none. Default Claude Code's client id (2.1.332).
        /// </summary>
        public string DefaultClientId
        {
            get => _DefaultClientId;
            set => _DefaultClientId = String.IsNullOrWhiteSpace(value) ? _BuiltInClientId : value.Trim();
        }

        /// <summary>
        /// Deadline for the token request, in seconds. Default 15, clamped to 1..120.
        /// </summary>
        public int TimeoutSeconds
        {
            get => _TimeoutSeconds;
            set => _TimeoutSeconds = value < 1 ? 1 : (value > 120 ? 120 : value);
        }

        /// <summary>
        /// Largest token endpoint answer accepted, in bytes. Default 65536, clamped to 1024..1048576. A larger answer fails
        /// the renewal without changing anything.
        /// </summary>
        public int MaximumResponseBytes
        {
            get => _MaximumResponseBytes;
            set => _MaximumResponseBytes = value < 1024 ? 1024 : (value > 1048576 ? 1048576 : value);
        }

        #endregion

        #region Private-Members

        private static readonly string _BuiltInClientId = "9d1c250a-e61b-44d9-88ed-5944d1962f5e";
        private static readonly HttpClient _DefaultClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
        private static readonly JsonSerializerOptions _Output = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private readonly RuntimeLoginLeases _Leases;
        private readonly ClaudeKeychainBridge _Bridge;
        private readonly HttpClient _Client;
        private readonly TimeProvider _Clock;
        private Uri _Endpoint = new Uri("https://platform.claude.com/v1/oauth/token");
        private string _DefaultClientId = _BuiltInClientId;
        private int _TimeoutSeconds = 15;
        private int _MaximumResponseBytes = 64 * 1024;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="leases">This host's login leases; renewal needs the exclusive lease.</param>
        /// <param name="bridge">This host's Keychain bridge (its Keychain, or a no-op bridge off macOS).</param>
        /// <param name="client">HTTP client for the token request, or null for a shared client without redirects.</param>
        /// <param name="clock">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">leases or bridge is null.</exception>
        public ClaudeLoginRenewer(RuntimeLoginLeases leases, ClaudeKeychainBridge bridge, HttpClient? client = null, TimeProvider? clock = null)
        {
            _Leases = leases ?? throw new ArgumentNullException(nameof(leases));
            _Bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
            _Client = client ?? _DefaultClient;
            _Clock = clock ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a saved login is due for renewal: its access token expires within <paramref name="leadMinutes"/>.
        /// </summary>
        /// <param name="login">The freshest saved login, or null.</param>
        /// <param name="leadMinutes">Renewal lead time in minutes.</param>
        /// <returns>True when it is due; false when it is fresh or cannot sign in at all.</returns>
        public bool IsDue(ClaudeStoredLogin? login, int leadMinutes)
        {
            if (login?.Freshness == null) return false;
            return login.Freshness.Value <= _Clock.GetUtcNow().AddMinutes(Math.Max(0, leadMinutes)).ToUnixTimeMilliseconds();
        }

        /// <summary>
        /// Renew a login's sign-in when it expires within <paramref name="leadMinutes"/>, or when a usage check was rejected
        /// for the copy whose freshness was <paramref name="rejectedFreshness"/> and nobody has renewed it since. Never waits
        /// for a running mission.
        /// </summary>
        /// <param name="loginId">Runtime login identifier (the lease key).</param>
        /// <param name="directory">Login directory exactly as given to <c>CLAUDE_CONFIG_DIR</c>.</param>
        /// <param name="leadMinutes">Renewal lead time in minutes (<c>RuntimeLogins.RenewalLeadMinutes</c>).</param>
        /// <param name="rejectedFreshness">Freshness of the saved login the provider rejected with 401, or null.</param>
        /// <param name="token">Cancellation token. Once new tokens are issued they are always saved.</param>
        /// <returns>The outcome and the sign-in expiry afterwards; never token material.</returns>
        /// <exception cref="ArgumentNullException">loginId or directory is null or empty.</exception>
        public async Task<RuntimeLoginRenewalReport> RenewIfDueAsync(string loginId, string directory, int leadMinutes, long? rejectedFreshness = null, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            DateTime attempted = _Clock.GetUtcNow().UtcDateTime;
            if (!_Leases.TryAcquireExclusive(loginId, out IDisposable? lease) || lease == null)
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.InUse, attempted, null);
            using (lease)
            using (await _Bridge.LockAsync(directory, token).ConfigureAwait(false))
            {
                return await RenewLeasedAsync(directory, leadMinutes, rejectedFreshness, attempted, token).ConfigureAwait(false);
            }
        }

        #endregion

        #region Private-Methods

        private async Task<RuntimeLoginRenewalReport> RenewLeasedAsync(string directory, int leadMinutes, long? rejectedFreshness, DateTime attempted, CancellationToken token)
        {
            ClaudeStoredLogin? current;
            try
            {
                // The Keychain may hold a newer refresh token; refreshing an older one would sign the login out.
                current = await ClaudeCredentialStore.ReadFreshestAsync(directory, _Bridge.Keychain, token).ConfigureAwait(false);
            }
            catch (IOException)
            {
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, attempted, null);
            }

            if (current?.Freshness == null || current.Document.ClaudeAiOauth == null)
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Rejected, attempted, null);

            long freshness = current.Freshness.Value;
            // What the report carries is when the sign-in ends (the refresh chain), never the access token's expiry: a
            // renewed token is always hours from expiring, which read as "Sign-in expires soon" on every renewed login.
            DateTime? expires = ClaudeCredentialStore.SignInEndOf(current.Document);
            bool rejected = rejectedFreshness.HasValue && freshness <= rejectedFreshness.Value;
            if (!rejected && !IsDue(current, leadMinutes))
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.NotNeeded, attempted, expires);

            ClaudeOAuthCredential oauth = current.Document.ClaudeAiOauth;
            ClaudeTokenRequest body = new ClaudeTokenRequest
            {
                RefreshToken = oauth.RefreshToken!,
                ClientId = String.IsNullOrWhiteSpace(oauth.ClientId) ? _DefaultClientId : oauth.ClientId!,
                Scope = oauth.Scopes == null || oauth.Scopes.Count == 0 ? null : String.Join(" ", oauth.Scopes.FindAll(s => !String.IsNullOrWhiteSpace(s)))
            };
            if (String.IsNullOrEmpty(body.Scope)) body.Scope = null;

            ClaudeTokenResponse? answer;
            try
            {
                using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
                deadline.CancelAfter(TimeSpan.FromSeconds(_TimeoutSeconds));
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _Endpoint)
                {
                    Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
                };
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                using HttpResponseMessage reply = await _Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
                string text = await ReadBoundedAsync(reply.Content, deadline.Token).ConfigureAwait(false);
                answer = Parse(text);
                if (reply.StatusCode == HttpStatusCode.BadRequest || reply.StatusCode == HttpStatusCode.Unauthorized)
                {
                    RuntimeLoginRenewalOutcomeEnum outcome = String.Equals(answer?.Error, "invalid_grant", StringComparison.Ordinal)
                        ? RuntimeLoginRenewalOutcomeEnum.Rejected : RuntimeLoginRenewalOutcomeEnum.Failed;
                    return RuntimeLoginRenewalReport.Create(outcome, attempted, expires);
                }

                if (!reply.IsSuccessStatusCode) return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, attempted, expires);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, attempted, expires);
            }
            catch (HttpRequestException)
            {
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, attempted, expires);
            }
            catch (InvalidDataException)
            {
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, attempted, expires);
            }

            if (answer == null || String.IsNullOrWhiteSpace(answer.AccessToken) || !answer.ExpiresIn.HasValue || answer.ExpiresIn.Value <= 0)
                return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, attempted, expires);

            long now = _Clock.GetUtcNow().ToUnixTimeMilliseconds();
            oauth.AccessToken = answer.AccessToken;
            // The endpoint may keep the existing refresh token by omitting it.
            if (!String.IsNullOrWhiteSpace(answer.RefreshToken)) oauth.RefreshToken = answer.RefreshToken;
            oauth.ExpiresAt = now + (answer.ExpiresIn.Value * 1000);
            if (answer.RefreshTokenExpiresIn.HasValue && answer.RefreshTokenExpiresIn.Value > 0)
                oauth.RefreshTokenExpiresAt = now + (answer.RefreshTokenExpiresIn.Value * 1000);
            if (!String.IsNullOrWhiteSpace(answer.Scope))
                oauth.Scopes = new System.Collections.Generic.List<string>(answer.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            string updated = JsonSerializer.Serialize(current.Document, _Output);

            // The old refresh token is now spent: save the new login even if the caller has since canceled.
            try { ClaudeCredentialStore.WriteFile(directory, updated); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Only the Keychain copy (when there is one) can still carry the new tokens.
                if (_Bridge.Keychain == null) return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Failed, attempted, expires);
            }

            if (_Bridge.Keychain != null)
            {
                try { await _Bridge.Keychain.WriteAsync(ClaudeCredentialStore.ServiceName(directory), updated, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception e) when (e is InvalidOperationException || e is IOException) { }
            }

            return RuntimeLoginRenewalReport.Create(RuntimeLoginRenewalOutcomeEnum.Renewed, attempted, ClaudeCredentialStore.SignInEndOf(current.Document));
        }

        private static ClaudeTokenResponse? Parse(string text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            try { return JsonSerializer.Deserialize<ClaudeTokenResponse>(text); }
            catch (JsonException) { return null; }
        }

        private async Task<string> ReadBoundedAsync(HttpContent content, CancellationToken token)
        {
            if (content.Headers.ContentLength > _MaximumResponseBytes) throw new InvalidDataException("The token endpoint answer is too large.");
            using Stream stream = await content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using MemoryStream buffer = new MemoryStream();
            byte[] chunk = new byte[8192];
            while (true)
            {
                int read = await stream.ReadAsync(chunk.AsMemory(), token).ConfigureAwait(false);
                if (read == 0) break;
                if (buffer.Length + read > _MaximumResponseBytes) throw new InvalidDataException("The token endpoint answer is too large.");
                buffer.Write(chunk, 0, read);
            }

            return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }

        #endregion
    }
}
