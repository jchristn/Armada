namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// The person at this computer, signed in to the linked Admiral for the acts a Harbor credential may not do: changing
    /// its settings, restarting it, pairing this Harbor, and verifying or adopting a runtime login. The session and its elevation live in memory
    /// only, so Harbor forgets them when it quits or when the Admiral address changes.
    /// </summary>
    public sealed class HarborPersonSession
    {
        #region Public-Members

        /// <summary>
        /// Raised when a person signs in or out. May come from any thread.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Who is signed in, or null.
        /// </summary>
        public string? Email { get; private set; } = null;

        /// <summary>
        /// The app's language, sent as Accept-Language with every request and as the language of a first sign-in, or null.
        /// </summary>
        public string? AcceptLanguage { get; set; } = null;

        /// <summary>
        /// Whether a person is signed in.
        /// </summary>
        public bool IsSignedIn
        {
            get { return _Options != null; }
        }

        #endregion

        #region Private-Members

        private const int _TimeoutMs = 60000;
        private const int _PageSize = 500;
        private readonly Func<string?> _BaseUrl;
        private readonly Func<CancellationToken, Task<string?>> _AskPassword;
        private readonly string _UserAgent;
        private readonly HttpMessageHandler? _Handler;
        private ArmadaClientOptions? _Options = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="baseUrl">Returns the Admiral's REST base URL, or null when its address is not valid.</param>
        /// <param name="askPassword">Asks for the password when an act needs fresh proof; null gives up.</param>
        /// <param name="userAgent">User agent of the app, or null for "Armada.Harbor".</param>
        /// <param name="handler">HTTP handler, or null for the default.</param>
        /// <exception cref="ArgumentNullException">baseUrl or askPassword is null.</exception>
        public HarborPersonSession(Func<string?> baseUrl, Func<CancellationToken, Task<string?>> askPassword, string? userAgent = null, HttpMessageHandler? handler = null)
        {
            _BaseUrl = baseUrl ?? throw new ArgumentNullException(nameof(baseUrl));
            _AskPassword = askPassword ?? throw new ArgumentNullException(nameof(askPassword));
            _UserAgent = userAgent ?? "Armada.Harbor";
            _Handler = handler;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The tenants an email belongs to, at most 100.
        /// </summary>
        /// <param name="email">Email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tenants, possibly none.</returns>
        /// <exception cref="ArgumentNullException">email is empty.</exception>
        /// <exception cref="ArmadaApiException">The Admiral cannot be reached or refuses.</exception>
        public async Task<List<TenantListEntry>> LookupTenantsAsync(string email, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(email)) throw new ArgumentNullException(nameof(email));
            string? baseUrl = _BaseUrl();
            if (baseUrl == null) return new List<TenantListEntry>();
            using (ArmadaClient client = new ArmadaClient(NewOptions(baseUrl), _Handler))
            {
                TenantLookupResult? found = await client.Auth.LookupTenantsAsync(email.Trim(), new PagedQuery { MaxResults = 100 }, token).ConfigureAwait(false);
                return found?.Tenants ?? new List<TenantListEntry>();
            }
        }

        /// <summary>
        /// Sign in.
        /// </summary>
        /// <param name="request">Email, tenant and password, or a one-time code. The client is filled in.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when signed in, else why not, as a message the Harbor app words in its language.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public async Task<ServerMessage?> SignInAsync(AuthenticateRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            string? baseUrl = _BaseUrl();
            if (baseUrl == null) return new ServerMessage(HarborMessages.SignInBadAddress);
            request.Client = CredentialClientEnum.Harbor;
            if (String.IsNullOrEmpty(request.Locale)) request.Locale = AcceptLanguage;
            ArmadaClientOptions options = NewOptions(baseUrl);
            try
            {
                using (ArmadaClient client = new ArmadaClient(options, _Handler))
                {
                    AuthenticateResult? result = await client.Auth.AuthenticateAsync(request, token).ConfigureAwait(false);
                    if (result == null || !result.Success || String.IsNullOrEmpty(result.Token)) return new ServerMessage(HarborMessages.SignInFailed);
                    if (result.PasswordChangeRequired) return new ServerMessage(HarborMessages.SignInNoPassword);
                    options.Token = result.Token;
                    WhoAmIResult? me = await client.Auth.WhoamiAsync(token).ConfigureAwait(false);
                    if (me?.User == null) return new ServerMessage(HarborMessages.SignInFailed);
                    options.AskPassword = _AskPassword;
                    Email = me.User.Email;
                    _Options = options;
                }
            }
            catch (ArmadaContractMismatchException mismatch)
            {
                return new ServerMessage(HarborMessages.ContractMismatch, "detail", mismatch.Message);
            }
            catch (ArmadaApiException ex)
            {
                if (ex.StatusCode == 429) return new ServerMessage(HarborMessages.SignInTooMany);
                return ex.StatusCode == 0 ? new ServerMessage(HarborMessages.Unreachable, "address", baseUrl) : new ServerMessage(HarborMessages.SignInFailed);
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return null;
        }

        /// <summary>
        /// A client that acts as the signed-in person. Dispose it after use. Clients share the elevation.
        /// </summary>
        /// <returns>The client, or null when nobody is signed in to the Admiral that Harbor is linked to now.</returns>
        public ArmadaClient? CreateClient()
        {
            ArmadaClientOptions? options = _Options;
            if (options == null) return null;
            if (!String.Equals(options.BaseUrl, _BaseUrl()?.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
            {
                Forget();
                return null;
            }

            options.AcceptLanguage = AcceptLanguage;
            ArmadaClient client = new ArmadaClient(options, _Handler);
            client.Unauthorized += (sender, args) =>
            {
                if (ReferenceEquals(_Options, options)) Forget();
            };
            return client;
        }

        /// <summary>
        /// Pair this Harbor: create its own credential as the signed-in person, who becomes the Harbor's owner. Needs fresh
        /// proof of presence, so the password may be asked for.
        /// </summary>
        /// <param name="harborId">This Harbor's ID.</param>
        /// <param name="name">Name of the credential, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credential's value, or why there is none.</returns>
        /// <exception cref="ArgumentNullException">harborId is empty.</exception>
        public async Task<HarborPairing> PairAsync(string harborId, string? name, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            using (ArmadaClient? client = CreateClient())
            {
                if (client == null) return HarborPairing.Failed(new ServerMessage(HarborMessages.SignInFirst));
                try
                {
                    Credential? created = await client.Credentials.CreateHarborAsync(new CredentialIssueRequest { HarborId = harborId.Trim(), Name = name }, token).ConfigureAwait(false);
                    return String.IsNullOrEmpty(created?.BearerToken) ? HarborPairing.Failed(new ServerMessage(HarborMessages.NoCredential)) : HarborPairing.Paired(created.BearerToken, created.Id);
                }
                catch (ArmadaApiException ex)
                {
                    if (ex.StatusCode == 0) return HarborPairing.Failed(new ServerMessage(HarborMessages.Unreachable, "address", client.BaseUrl));
                    if (ex.StatusCode == 401) return HarborPairing.Failed(new ServerMessage(HarborMessages.SessionEnded));
                    return HarborPairing.Failed(new ServerMessage(HarborMessages.PairRefused, "error", ex.Message));
                }
            }
        }

        /// <summary>
        /// Unpair this Harbor: revoke every credential the Admiral holds for it. The Harbor, its logs and its history stay.
        /// </summary>
        /// <param name="harborId">This Harbor's ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when none is left, also when there was none; else why not, as a message the Harbor app words in its language.</returns>
        /// <exception cref="ArgumentNullException">harborId is empty.</exception>
        public Task<ServerMessage?> UnpairAsync(string harborId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            return RevokeHarborCredentialsAsync(harborId.Trim(), null, token);
        }

        /// <summary>
        /// After pairing again and saving the new access key: revoke every other credential the Admiral holds for this
        /// Harbor, so an earlier token (in a settings backup, say) stops working.
        /// </summary>
        /// <param name="harborId">This Harbor's ID.</param>
        /// <param name="keepCredentialId">The new credential, which stays.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when only the new one is left; else why not, as a message the Harbor app words in its language.</returns>
        /// <exception cref="ArgumentNullException">harborId or keepCredentialId is empty.</exception>
        public Task<ServerMessage?> RevokeEarlierAsync(string harborId, string keepCredentialId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (String.IsNullOrWhiteSpace(keepCredentialId)) throw new ArgumentNullException(nameof(keepCredentialId));
            return RevokeHarborCredentialsAsync(harborId.Trim(), keepCredentialId.Trim(), token);
        }

        /// <summary>
        /// Revoke one credential, such as a new Harbor credential whose access key could not be saved.
        /// </summary>
        /// <param name="credentialId">The credential.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when it is gone, also when it was gone already; else why not.</returns>
        /// <exception cref="ArgumentNullException">credentialId is empty.</exception>
        public async Task<ServerMessage?> RevokeCredentialAsync(string credentialId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            using (ArmadaClient? client = CreateClient())
            {
                if (client == null) return new ServerMessage(HarborMessages.SignInFirst);
                try
                {
                    await client.Credentials.DeleteAsync(credentialId.Trim(), token).ConfigureAwait(false);
                    return null;
                }
                catch (ArmadaApiException ex) when (ex.StatusCode == 404)
                {
                    return null;
                }
                catch (ArmadaApiException ex)
                {
                    return Refused(ex, client);
                }
            }
        }

        /// <summary>
        /// Sign out: forget the session, and end it on the Admiral when that can be reached.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task SignOutAsync(CancellationToken token = default)
        {
            using (ArmadaClient? client = CreateClient())
            {
                Forget();
                if (client == null) return;
                try
                {
                    await client.Auth.SignOutAsync(token).ConfigureAwait(false);
                }
                catch (ArmadaApiException)
                {
                    // Forgotten here; the session ends by itself on the Admiral.
                }
            }
        }

        #endregion

        #region Private-Methods

        private async Task<ServerMessage?> RevokeHarborCredentialsAsync(string scope, string? keep, CancellationToken token)
        {
            using (ArmadaClient? client = CreateClient())
            {
                if (client == null) return new ServerMessage(HarborMessages.SignInFirst);
                try
                {
                    List<string> found = new List<string>();
                    for (int skip = 0; ; skip += _PageSize)
                    {
                        EnumerationResult<Credential>? page = await client.Credentials.ListAsync(new PagedQuery { MaxResults = _PageSize, Skip = skip }, token).ConfigureAwait(false);
                        List<Credential> credentials = page?.Objects ?? new List<Credential>();
                        foreach (Credential credential in credentials)
                        {
                            if (credential.Kind == CredentialKindEnum.Harbor && String.Equals(credential.Scope, scope, StringComparison.Ordinal)
                                && !String.Equals(credential.Id, keep, StringComparison.Ordinal)) found.Add(credential.Id);
                        }

                        if (credentials.Count < _PageSize) break;
                    }

                    foreach (string id in found)
                    {
                        try
                        {
                            await client.Credentials.DeleteAsync(id, token).ConfigureAwait(false);
                        }
                        catch (ArmadaApiException ex) when (ex.StatusCode == 404)
                        {
                            // Revoked elsewhere in the meantime.
                        }
                    }

                    return null;
                }
                catch (ArmadaApiException ex)
                {
                    return Refused(ex, client);
                }
            }
        }

        private static ServerMessage Refused(ArmadaApiException ex, ArmadaClient client)
        {
            if (ex.StatusCode == 0) return new ServerMessage(HarborMessages.Unreachable, "address", client.BaseUrl);
            if (ex.StatusCode == 401) return new ServerMessage(HarborMessages.SessionEnded);
            return new ServerMessage(HarborMessages.RevokeRefused, "error", ex.Message);
        }

        private ArmadaClientOptions NewOptions(string baseUrl)
        {
            return new ArmadaClientOptions(baseUrl) { TimeoutMs = _TimeoutMs, UserAgent = _UserAgent, AcceptLanguage = AcceptLanguage };
        }

        private void Forget()
        {
            _Options = null;
            Email = null;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }
}
