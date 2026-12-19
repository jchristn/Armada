namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Creates, changes and removes notification endpoints (AG-5.11). An endpoint's URL is checked by the outbound address
    /// policy when it is written and again on every send. Its signing secret is made here, kept in the vault and shown once, on
    /// creation and on rotation. Its credential, sent as a bearer token, is a secret of the vault that a tenant admin stored,
    /// named by id or name; no value passes through an endpoint's routes, and a read returns neither.
    /// </summary>
    public sealed class NotificationEndpointService
    {
        #region Public-Members

        /// <summary>
        /// Most events one endpoint subscribes to.
        /// </summary>
        public const int MaxEvents = 50;

        /// <summary>
        /// Longest cooldown, seconds (one day).
        /// </summary>
        public const int MaxCooldownSeconds = 86400;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Secrets;
        private readonly IOutboundAddressPolicy _Policy;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="secrets">Secret store.</param>
        /// <param name="policy">Outbound address policy.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public NotificationEndpointService(DatabaseDriver database, ISecretStore secrets, IOutboundAddressPolicy policy, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create an endpoint. Its signing secret is in the result, once.
        /// </summary>
        /// <param name="caller">Who creates it.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="request">Name, URL, events, severity, cooldown and an optional credential.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint and its signing secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller, tenantId or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a field is not accepted, the URL is refused or the credential names no secret.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the tenant has an endpoint of that name.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the change decides where a secret is sent and the caller may not.</exception>
        public async Task<NotificationEndpointWriteResult> CreateAsync(AuthContext caller, string tenantId, NotificationEndpointRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(tenantId);
            ArgumentNullException.ThrowIfNull(request);
            string? userId = caller.UserId;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            NotificationEndpoint endpoint = new NotificationEndpoint { TenantId = tenantId, CreatedByUserId = userId, CreatedUtc = now, LastUpdateUtc = now };
            endpoint.Name = Name(request.Name ?? throw new ArgumentException("Name is required."));
            endpoint.Url = await UrlAsync(tenantId, request.Url ?? throw new ArgumentException("Url is required."), token).ConfigureAwait(false);
            endpoint.Events = Events(request.Events ?? throw new ArgumentException("Events is required: event names, or \"*\" for all."));
            if (request.MinSeverity.HasValue) endpoint.MinSeverity = request.MinSeverity.Value;
            if (request.CooldownSeconds.HasValue) endpoint.CooldownSeconds = Cooldown(request.CooldownSeconds.Value);
            if (request.Active.HasValue) endpoint.Active = request.Active.Value;

            if (!String.IsNullOrEmpty(request.CredentialSecret)) endpoint.CredentialSecretId = await CredentialAsync(tenantId, request.CredentialSecret, token).ConfigureAwait(false);
            await SecretDestinationRule.RequireAsync(_Database, caller, null, SecretDestination.Of(endpoint), token).ConfigureAwait(false);

            string signing = NotificationSigner.NewSecret();
            Secret signingSecret = await _Secrets.CreateAsync(tenantId, SecretName(endpoint.Id, "signing"), SecretKindEnum.WebhookSecret, signing, "Signs deliveries to notification endpoint " + endpoint.Name, userId, token).ConfigureAwait(false);
            endpoint.SigningSecretId = signingSecret.Id;
            try
            {
                await _Database.NotificationEndpoints.CreateAsync(endpoint, token).ConfigureAwait(false);
            }
            catch
            {
                await DeleteSigningSecretAsync(endpoint, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            return new NotificationEndpointWriteResult { Endpoint = endpoint, SigningSecret = signing };
        }

        /// <summary>
        /// Change an endpoint: a field left out is kept. An empty credential removes it; RotateSecret makes a new signing secret,
        /// returned once.
        /// </summary>
        /// <param name="caller">Who changes it.</param>
        /// <param name="endpoint">The endpoint as stored.</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint, and its new signing secret when it was rotated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller, endpoint or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a field is not accepted or the URL is refused.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the change decides where a secret is sent and the caller may not.</exception>
        public async Task<NotificationEndpointWriteResult> UpdateAsync(AuthContext caller, NotificationEndpoint endpoint, NotificationEndpointRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(endpoint);
            ArgumentNullException.ThrowIfNull(request);
            string? userId = caller.UserId;
            SecretDestination before = SecretDestination.Of(endpoint);
            if (request.Name != null) endpoint.Name = Name(request.Name);
            if (request.Url != null) endpoint.Url = await UrlAsync(endpoint.TenantId, request.Url, token).ConfigureAwait(false);
            if (request.Events != null) endpoint.Events = Events(request.Events);
            if (request.MinSeverity.HasValue) endpoint.MinSeverity = request.MinSeverity.Value;
            if (request.CooldownSeconds.HasValue) endpoint.CooldownSeconds = Cooldown(request.CooldownSeconds.Value);
            if (request.Active.HasValue) endpoint.Active = request.Active.Value;

            NotificationEndpointWriteResult result = new NotificationEndpointWriteResult { Endpoint = endpoint };
            if (request.CredentialSecret != null)
                endpoint.CredentialSecretId = request.CredentialSecret.Length == 0 ? null : await CredentialAsync(endpoint.TenantId, request.CredentialSecret, token).ConfigureAwait(false);
            await SecretDestinationRule.RequireAsync(_Database, caller, before, SecretDestination.Of(endpoint), token).ConfigureAwait(false);

            if (request.RotateSecret || String.IsNullOrEmpty(endpoint.SigningSecretId))
            {
                string signing = NotificationSigner.NewSecret();
                Secret? stored = String.IsNullOrEmpty(endpoint.SigningSecretId) ? null : await _Secrets.ReadAsync(endpoint.TenantId, endpoint.SigningSecretId, token).ConfigureAwait(false);
                if (stored != null) await _Secrets.UpdateAsync(stored, null, null, signing, userId, token).ConfigureAwait(false);
                else endpoint.SigningSecretId = (await _Secrets.CreateAsync(endpoint.TenantId, SecretName(endpoint.Id, "signing"), SecretKindEnum.WebhookSecret, signing, "Signs deliveries to notification endpoint " + endpoint.Name, userId, token).ConfigureAwait(false)).Id;
                result.SigningSecret = signing;
            }

            endpoint.LastUpdateUtc = _Time.GetUtcNow().UtcDateTime;
            await _Database.NotificationEndpoints.UpdateAsync(endpoint, token).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Remove an endpoint, its signing secret and its delivery log. The credential stays in the vault.
        /// </summary>
        /// <param name="endpoint">The endpoint.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when endpoint is null.</exception>
        public async Task DeleteAsync(NotificationEndpoint endpoint, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            await _Database.NotificationEndpoints.DeleteAsync(endpoint.Id, token).ConfigureAwait(false);
            await DeleteSigningSecretAsync(endpoint, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task DeleteSigningSecretAsync(NotificationEndpoint endpoint, CancellationToken token)
        {
            if (String.IsNullOrEmpty(endpoint.SigningSecretId)) return;
            try
            {
                await _Secrets.DeleteAsync(endpoint.TenantId, endpoint.SigningSecretId, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                // A secret left over is named after the endpoint; an admin can remove it from the vault.
                _ = ex;
            }
        }

        private async Task<string> CredentialAsync(string tenantId, string idOrName, CancellationToken token)
        {
            Secret? secret = await _Secrets.ReadAsync(tenantId, idOrName.Trim(), token).ConfigureAwait(false);
            if (secret == null) throw new ArgumentException("CredentialSecret names no secret of the vault. Store it first (POST /api/v1/secrets), then name it here.");
            await SecretKinds.RequireSendableAsync(_Database, secret, token).ConfigureAwait(false);
            return secret.Id;
        }

        private async Task<string> UrlAsync(string tenantId, string url, CancellationToken token)
        {
            string value = url.Trim();
            if (value.Length == 0 || value.Length > NotificationEndpoint.MaxUrlLength) throw new ArgumentException("Url must be 1 to " + NotificationEndpoint.MaxUrlLength + " characters.");
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                throw new ArgumentException("Url must be an absolute http or https address.");
            if (!String.IsNullOrEmpty(uri.UserInfo)) throw new ArgumentException("Url must not carry a user name or password; give a credential instead.");
            await _Policy.EnsureAllowedAsync(tenantId, value, "Url", token).ConfigureAwait(false);
            return value;
        }

        private static string Name(string name)
        {
            string value = name.Trim();
            if (value.Length == 0 || value.Length > NotificationEndpoint.MaxNameLength) throw new ArgumentException("Name must be 1 to " + NotificationEndpoint.MaxNameLength + " characters.");
            return value;
        }

        private static List<string> Events(List<string> events)
        {
            List<string> names = events.Where(e => !String.IsNullOrWhiteSpace(e)).Select(e => e.Trim()).Distinct(StringComparer.Ordinal).ToList();
            if (names.Count == 0) throw new ArgumentException("Events needs at least one event name, or \"*\" for all.");
            if (names.Count > MaxEvents) throw new ArgumentException("An endpoint subscribes to at most " + MaxEvents + " events.");
            foreach (string name in names)
                if (!NotificationEventCatalog.IsSubscribable(name)) throw new ArgumentException("Unknown notification event " + name + ". GET /api/v1/notification-endpoints/events lists them.");
            return names.Contains(NotificationEventCatalog.All) ? new List<string> { NotificationEventCatalog.All } : names;
        }

        private static int Cooldown(int seconds)
        {
            if (seconds < 0 || seconds > MaxCooldownSeconds) throw new ArgumentException("CooldownSeconds must be 0 to " + MaxCooldownSeconds + ".");
            return seconds;
        }

        private static string SecretName(string endpointId, string use)
        {
            return "notify." + endpointId + "." + use;
        }

        #endregion
    }
}
