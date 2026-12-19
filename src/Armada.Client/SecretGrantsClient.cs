namespace Armada.Client
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Secret grants and the record of their use (AG-8.4, AG-8.5). No call returns a value.
    /// </summary>
    public sealed class SecretGrantsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal SecretGrantsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/secret-grants/enumerate: one page of grants with their state and containment level.
        /// </summary>
        /// <param name="query">Filters and paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateSecretGrants")]
        public Task<EnumerationResult<SecretGrant>?> EnumerateAsync(SecretGrantQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<SecretGrant>>("/api/v1/secret-grants/enumerate", query ?? new SecretGrantQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/secret-grants: the first page of grants.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listSecretGrants")]
        public Task<EnumerationResult<SecretGrant>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<SecretGrant>>("/api/v1/secret-grants", null, token);
        }

        /// <summary>
        /// GET /api/v1/secret-grants/{id}: one grant.
        /// </summary>
        /// <param name="grantId">Grant id (sgr_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getSecretGrant")]
        public Task<SecretGrant?> GetAsync(string grantId, CancellationToken token = default)
        {
            return _Transport.GetAsync<SecretGrant>($"/api/v1/secret-grants/{ArmadaQueryString.Escape(grantId)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/secret-grants: grant a secret. A tenant admin's act from an elevated session.
        /// </summary>
        /// <param name="request">What to grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createSecretGrant")]
        public Task<SecretGrant?> GrantAsync(SecretGrantRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<SecretGrant>("/api/v1/secret-grants", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/secret-grants/preview: what a grant would do. Stores nothing.
        /// </summary>
        /// <param name="request">What to grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewSecretGrant")]
        public Task<SecretGrantPreview?> PreviewAsync(SecretGrantRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<SecretGrantPreview>("/api/v1/secret-grants/preview", request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/secret-grants/{id}: take a grant back, and every grant passed down from it.
        /// </summary>
        /// <param name="grantId">Grant id (sgr_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revokeSecretGrant")]
        public Task RevokeAsync(string grantId, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/secret-grants/{ArmadaQueryString.Escape(grantId)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/secret-uses/enumerate: which run received which secret, when and where.
        /// </summary>
        /// <param name="query">Filters and paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateSecretUses")]
        public Task<EnumerationResult<SecretUse>?> EnumerateUsesAsync(SecretUseQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<SecretUse>>("/api/v1/secret-uses/enumerate", query ?? new SecretUseQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/secret-uses: the latest uses.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listSecretUses")]
        public Task<EnumerationResult<SecretUse>?> ListUsesAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<SecretUse>>("/api/v1/secret-uses", null, token);
        }

        #endregion
    }
}
