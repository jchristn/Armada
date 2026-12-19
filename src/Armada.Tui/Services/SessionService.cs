namespace Armada.Tui.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Tui.Services.Credentials;

    /// <summary>
    /// Login and session handling (W1.14): the dashboard's email, tenant lookup, tenant picker, password flow and the
    /// token flow (validated with <c>whoami</c>), token storage per server profile in the credential store, resume on
    /// start (stored token or <c>ARMADA_TOKEN</c>), roles from <c>whoami</c>, proxy-mode context, and 401 handling
    /// (the client's Unauthorized hook expires the session on the UI loop). Async methods may be awaited from any
    /// thread; events are raised on the UI loop through the dispatcher.
    /// </summary>
    public class SessionService
    {
        #region Public-Members

        /// <summary>
        /// The client for the active profile. Replaced when the profile changes. Never null.
        /// </summary>
        public ArmadaClient Client { get; private set; }

        /// <summary>
        /// Active server profile. Never null.
        /// </summary>
        public ServerProfile Profile { get; private set; }

        /// <summary>
        /// Signed-in identity, or null.
        /// </summary>
        public WhoAmIResult? Identity { get; private set; } = null;

        /// <summary>
        /// Proxy session context when connected through Armada.Proxy, or null.
        /// </summary>
        public ProxySessionContext? Proxy { get; private set; } = null;

        /// <summary>
        /// What a refused password says (English translation key). It does not say which of the two was wrong.
        /// </summary>
        public const string PasswordRefused = "The email or password is not right. Check both and try again. If you forgot the password, an administrator can set a new one for you.";

        /// <summary>
        /// True when signed in.
        /// </summary>
        public bool IsSignedIn
        {
            get { return Identity != null; }
        }

        /// <summary>
        /// Global admin (the dashboard's isAdmin).
        /// </summary>
        public bool IsGlobalAdmin
        {
            get { return Identity?.User?.IsAdmin ?? false; }
        }

        /// <summary>
        /// Tenant admin (global admins included).
        /// </summary>
        public bool IsTenantAdmin
        {
            get { return IsGlobalAdmin || (Identity?.User?.IsTenantAdmin ?? false); }
        }

        /// <summary>
        /// The server was upgraded from an older version, so it has a What Changed page. Read after each sign-in.
        /// </summary>
        public bool ServerUpgraded { get; set; } = false;

        /// <summary>
        /// Signed-in email, or empty.
        /// </summary>
        public string UserEmail
        {
            get { return Identity?.User?.Email ?? ""; }
        }

        /// <summary>
        /// Tenant name, or empty.
        /// </summary>
        public string TenantName
        {
            get { return Identity?.Tenant?.Name ?? ""; }
        }

        /// <summary>
        /// Current token (a session or a personal token), or null.
        /// </summary>
        public string? Token
        {
            get { return Client.Options.Token ?? Client.Options.BearerToken; }
        }

        /// <summary>
        /// Raised on the UI loop after sign-in.
        /// </summary>
        public event EventHandler? SignedIn;

        /// <summary>
        /// Raised on the UI loop after sign-out or expiry, with an English reason (null for a user sign-out).
        /// </summary>
        public event EventHandler<string?>? SignedOut;

        /// <summary>
        /// Asks for the password when an act needs fresh proof that the person is present, or null to let the act fail.
        /// </summary>
        public Func<System.Threading.CancellationToken, Task<string?>>? AskPassword { get; set; } = null;

        #endregion

        #region Private-Members

        private const int _TenantLookupPageSize = 100;
        private readonly Func<string, ArmadaClient> _ClientFactory;
        private readonly ICredentialStore _Credentials;
        private readonly PreferencesService _Prefs;
        private readonly IUiDispatcher _Dispatcher;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate for a profile.
        /// </summary>
        /// <param name="profile">Server profile.</param>
        /// <param name="clientFactory">Creates a client for a base URL (tests inject stub handlers).</param>
        /// <param name="credentials">Credential store.</param>
        /// <param name="prefs">Preferences.</param>
        /// <param name="dispatcher">UI dispatcher.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public SessionService(ServerProfile profile, Func<string, ArmadaClient> clientFactory, ICredentialStore credentials, PreferencesService prefs, IUiDispatcher dispatcher)
        {
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _ClientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
            _Credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
            _Prefs = prefs ?? throw new ArgumentNullException(nameof(prefs));
            _Dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            Client = CreateClient(profile.Url);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Credential store key for a profile.
        /// </summary>
        /// <param name="profile">Profile.</param>
        /// <returns>Key.</returns>
        public static string CredentialKey(ServerProfile profile)
        {
            return "profile:" + profile.Name + "@" + profile.Url;
        }

        /// <summary>
        /// Switch to another profile (signs out of the current one without deleting its stored token).
        /// </summary>
        /// <param name="profile">Profile.</param>
        public void SwitchProfile(ServerProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            Identity = null;
            Proxy = null;
            Profile = profile;
            Client.Dispose();
            Client = CreateClient(profile.Url);
            _Prefs.Current.ActiveProfile = profile.Name;
            _Prefs.Save();
        }

        /// <summary>
        /// Resume a session from <paramref name="envToken"/> or the stored token. Returns false (signed out) when no
        /// token exists or it is rejected.
        /// </summary>
        /// <param name="envToken">Token from the environment, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when signed in.</returns>
        public async Task<bool> TryResumeAsync(string? envToken, CancellationToken token = default)
        {
            string? stored = !String.IsNullOrWhiteSpace(envToken) ? envToken : await _Credentials.GetAsync(CredentialKey(Profile), token).ConfigureAwait(false);
            if (String.IsNullOrWhiteSpace(stored)) return false;
            SignInResult result = await SignInWithTokenAsync(stored!, String.IsNullOrWhiteSpace(envToken), token).ConfigureAwait(false);
            return result.Success;
        }

        /// <summary>
        /// Look up the tenants for an email (the first login step).
        /// </summary>
        /// <param name="email">Email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Every tenant (possibly empty), read one bounded page at a time.</returns>
        /// <exception cref="ArmadaApiException">Thrown when the lookup fails.</exception>
        public async Task<List<TenantListEntry>> LookupTenantsAsync(string email, CancellationToken token = default)
        {
            // The picker needs every tenant, so follow the continuation token to the end.
            List<TenantListEntry> tenants = new List<TenantListEntry>();
            PagedQuery query = new PagedQuery { MaxResults = _TenantLookupPageSize };
            while (true)
            {
                token.ThrowIfCancellationRequested();
                TenantLookupResult? result = await Client.Auth.LookupTenantsAsync(email.Trim(), query, token).ConfigureAwait(false);
                if (result == null) break;
                tenants.AddRange(result.Tenants);
                if (!query.MoveNext(result.ContinuationToken)) break;
            }

            return tenants;
        }

        /// <summary>
        /// Sign in with email, tenant, and password.
        /// </summary>
        /// <param name="email">Email.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="password">Password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Result (English error on failure, like the dashboard).</returns>
        public async Task<SignInResult> SignInWithPasswordAsync(string email, string tenantId, string password, CancellationToken token = default)
        {
            try
            {
                AuthenticateRequest req = new AuthenticateRequest();
                req.Email = email.Trim();
                req.TenantId = tenantId;
                req.Password = password;
                req.Locale = Client.Options.AcceptLanguage;
                req.Client = Armada.Core.Enums.CredentialClientEnum.Tui;
                AuthenticateResult? result = await Client.Auth.AuthenticateAsync(req, token).ConfigureAwait(false);
                if (result == null || !result.Success || String.IsNullOrEmpty(result.Token)) return SignInResult.Fail(PasswordRefused);
                Profile.LastUser = email.Trim();
                Profile.LastTenantId = tenantId;
                Profile.AuthMethod = "password";
                SignInResult signed = await SignInWithTokenAsync(result.Token!, true, token).ConfigureAwait(false);
                return signed.Success ? signed : SignInResult.Fail(PasswordRefused);
            }
            catch (ArmadaContractMismatchException mismatch)
            {
                return SignInResult.Fail(mismatch.Message);
            }
            catch (ArmadaApiException)
            {
                return SignInResult.Fail(PasswordRefused);
            }
        }

        /// <summary>
        /// Sign in with a personal token or a session (validated with <c>whoami</c>).
        /// </summary>
        /// <param name="accessToken">Personal token or session.</param>
        /// <param name="store">Store the token in the credential store.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Result (English error "Token sign-in failed." on failure).</returns>
        public async Task<SignInResult> SignInWithTokenAsync(string accessToken, bool store, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(accessToken)) return SignInResult.Fail("Token sign-in failed.");
            string secret = accessToken.Trim();

            // The Admiral takes a session and a personal token in either header; a proxy in between may pass only one.
            for (int scheme = 0; scheme < 2; scheme++)
            {
                ClearCredentials();
                if (scheme == 0) Client.Options.Token = secret;
                else Client.Options.BearerToken = secret;
                WhoAmIResult? me;
                try
                {
                    me = await Client.Auth.WhoamiAsync(token).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex) when (ex.IsUnauthorized || ex.StatusCode == 403)
                {
                    continue;
                }
                catch (ArmadaContractMismatchException mismatch)
                {
                    ClearCredentials();
                    return SignInResult.Fail(mismatch.Message);
                }
                catch (ArmadaApiException)
                {
                    ClearCredentials();
                    return SignInResult.Fail("Token sign-in failed.");
                }

                if (me == null || me.User == null) continue;

                try { Proxy = await Client.Auth.GetProxySessionContextAsync(token).ConfigureAwait(false); }
                catch (ArmadaApiException) { Proxy = null; }

                if (store) await _Credentials.SetAsync(CredentialKey(Profile), secret, token).ConfigureAwait(false);
                if (Profile.AuthMethod != "password" || String.IsNullOrEmpty(Profile.LastUser)) Profile.LastUser = me.User.Email;
                Profile.LastUsedUtc = DateTime.UtcNow;
                _Prefs.Current.ActiveProfile = Profile.Name;
                _Prefs.Save();
                _Dispatcher.Post(() =>
                {
                    Identity = me;
                    SignedIn?.Invoke(this, EventArgs.Empty);
                });
                return SignInResult.Ok();
            }

            ClearCredentials();
            return SignInResult.Fail("Token sign-in failed.");
        }

        /// <summary>
        /// Mark the token login method on the profile (called by the login screen before signing in).
        /// </summary>
        public void UseApiKeyMethod()
        {
            Profile.AuthMethod = "apikey";
        }

        /// <summary>
        /// Sign out: forget the stored token and raise <see cref="SignedOut"/>.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task SignOutAsync(CancellationToken token = default)
        {
            // A session ends on the Admiral too. A pasted token is only forgotten here.
            if (Armada.Core.Services.CredentialTokens.IsSession(Token))
            {
                try { await Client.Auth.SignOutAsync(token).ConfigureAwait(false); }
                catch (ArmadaApiException) { }
            }

            await _Credentials.DeleteAsync(CredentialKey(Profile), token).ConfigureAwait(false);
            ClearCredentials();
            _Dispatcher.Post(() => EndSession(null));
        }

        /// <summary>
        /// Expire the session after a 401 (keeps nothing; the user signs in again). Call on the UI loop.
        /// </summary>
        /// <param name="reason">English reason.</param>
        public void Expire(string reason)
        {
            if (!IsSignedIn) return;
            ClearCredentials();
            EndSession(reason);
        }

        #endregion

        #region Private-Methods

        private ArmadaClient CreateClient(string url)
        {
            ArmadaClient client = _ClientFactory(url);
            client.Options.AskPassword = token => AskPassword != null ? AskPassword(token) : Task.FromResult<string?>(null);
            client.Unauthorized += (s, e) => _Dispatcher.Post(() => Expire("Your session expired. Sign in again."));
            return client;
        }

        private void ClearCredentials()
        {
            Client.Options.Token = null;
            Client.Options.BearerToken = null;
            Client.Options.Elevation = null;
        }

        private void EndSession(string? reason)
        {
            Identity = null;
            Proxy = null;
            SignedOut?.Invoke(this, reason);
        }

        #endregion
    }
}
