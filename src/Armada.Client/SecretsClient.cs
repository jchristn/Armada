namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The vault (AG-4.1 to AG-4.3): secrets without their values, writing one, the reveal, the reveal scope of a personal token,
    /// and the private networks a tenant's outbound requests may reach.
    /// </summary>
    public sealed class SecretsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal SecretsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/secrets/enumerate: one page of secrets, never with a value.
        /// </summary>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateSecrets")]
        public Task<EnumerationResult<Secret>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Secret>>("/api/v1/secrets/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/secrets: the first page of secrets.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listSecrets")]
        public Task<EnumerationResult<Secret>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Secret>>("/api/v1/secrets", null, token);
        }

        /// <summary>
        /// GET /api/v1/secrets/{id}: one secret by id or name, without its value.
        /// </summary>
        /// <param name="idOrName">Secret id (sec_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getSecret")]
        public Task<Secret?> GetAsync(string idOrName, CancellationToken token = default)
        {
            return _Transport.GetAsync<Secret>($"/api/v1/secrets/{ArmadaQueryString.Escape(idOrName)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/secrets: store a secret. A tenant admin's act from an elevated session.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="value">Value.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="description">Description, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, without its value.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createSecret")]
        public Task<Secret?> CreateAsync(string name, string value, SecretKindEnum kind = SecretKindEnum.Token, string? description = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<Secret>("/api/v1/secrets", new SecretWriteRequest { Name = name, Value = value, Kind = kind, Description = description }, null, token);
        }

        /// <summary>
        /// POST /api/v1/secrets: store a secret, or name one that a Harbor holds or a provider answers. A tenant admin's act from an
        /// elevated session.
        /// </summary>
        /// <param name="secret">The secret. A value only for one the Admiral stores.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, without its value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when secret is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown on a non-success response.</exception>
        [DashboardExport("createSecretReference")]
        public Task<Secret?> CreateAsync(SecretWriteRequest secret, CancellationToken token = default)
        {
            if (secret == null) throw new ArgumentNullException(nameof(secret));
            return _Transport.PostAsync<Secret>("/api/v1/secrets", secret, null, token);
        }

        /// <summary>
        /// POST /api/v1/vault/rotate-key: change the master key and encrypt every stored value again under it. A global admin's act
        /// from an elevated session. Older database backups need the old key.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was encrypted again.</returns>
        /// <exception cref="ArmadaApiException">Thrown on a non-success response.</exception>
        [DashboardExport("rotateMasterKey")]
        public Task<MasterKeyChange?> RotateMasterKeyAsync(CancellationToken token = default)
        {
            return _Transport.PostAsync<MasterKeyChange>("/api/v1/vault/rotate-key", null, null, token);
        }

        /// <summary>
        /// PUT /api/v1/secrets/{id}: rename, describe or replace the value. Null leaves a part as it is.
        /// </summary>
        /// <param name="idOrName">Secret id or name.</param>
        /// <param name="change">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, without its value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateSecret")]
        public Task<Secret?> UpdateAsync(string idOrName, SecretWriteRequest change, CancellationToken token = default)
        {
            if (change == null) throw new ArgumentNullException(nameof(change));
            return _Transport.PutAsync<Secret>($"/api/v1/secrets/{ArmadaQueryString.Escape(idOrName)}", change, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/secrets/{id}.
        /// </summary>
        /// <param name="idOrName">Secret id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteSecret")]
        public Task DeleteAsync(string idOrName, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/secrets/{ArmadaQueryString.Escape(idOrName)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/secrets/{id}/reveal: read a secret's value. A tenant admin's elevated session gives a reason; a personal
        /// token scoped to the secret may leave it out.
        /// </summary>
        /// <param name="idOrName">Secret id or name.</param>
        /// <param name="reason">Why the value is needed, or null for a scoped token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revealSecret")]
        public Task<RevealedSecret?> RevealAsync(string idOrName, string? reason = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<RevealedSecret>($"/api/v1/secrets/{ArmadaQueryString.Escape(idOrName)}/reveal", new RevealRequest { Reason = reason }, null, token);
        }

        /// <summary>
        /// GET /api/v1/credentials/{id}/reveal-scope: the secrets a personal token may reveal.
        /// </summary>
        /// <param name="credentialId">Token id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scope.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getRevealScope")]
        public Task<RevealScope?> GetRevealScopeAsync(string credentialId, CancellationToken token = default)
        {
            return _Transport.GetAsync<RevealScope>($"/api/v1/credentials/{ArmadaQueryString.Escape(credentialId)}/reveal-scope", null, token);
        }

        /// <summary>
        /// PUT /api/v1/credentials/{id}/reveal-scope: name the secrets a personal token may reveal. A tenant admin's act from an
        /// elevated session; an empty list takes the right away.
        /// </summary>
        /// <param name="credentialId">Token id.</param>
        /// <param name="secrets">Secrets by id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The scope.</returns>
        /// <exception cref="ArgumentNullException">Thrown when secrets is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setRevealScope")]
        public Task<RevealScope?> SetRevealScopeAsync(string credentialId, List<string> secrets, CancellationToken token = default)
        {
            if (secrets == null) throw new ArgumentNullException(nameof(secrets));
            RevealScopeRequest body = new RevealScopeRequest();
            body.Secrets.AddRange(secrets);
            return _Transport.PutAsync<RevealScope>($"/api/v1/credentials/{ArmadaQueryString.Escape(credentialId)}/reveal-scope", body, null, token);
        }

        /// <summary>
        /// GET /api/v1/outbound/allowed-networks: the private networks the tenant's outbound requests may reach.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The list.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getOutboundAllowedNetworks")]
        public Task<OutboundAllowedNetworks?> GetAllowedNetworksAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<OutboundAllowedNetworks>("/api/v1/outbound/allowed-networks", null, token);
        }

        /// <summary>
        /// PUT /api/v1/outbound/allowed-networks: replace the tenant's allowed private networks.
        /// </summary>
        /// <param name="request">The whole list.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setOutboundAllowedNetworks")]
        public Task<OutboundAllowedNetworks?> SetAllowedNetworksAsync(OutboundAllowedNetworksRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return _Transport.PutAsync<OutboundAllowedNetworks>("/api/v1/outbound/allowed-networks", request, null, token);
        }

        #endregion
    }
}
