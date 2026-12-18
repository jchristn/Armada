namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Credentials API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class CredentialsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal CredentialsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listCredentials</c>: GET '/api/v1/credentials'.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listCredentials")]
        public Task<EnumerationResult<Credential>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Credential>>("/api/v1/credentials", null, token);
        }

        /// <summary>
        /// GET /api/v1/credentials: the page the query names. Walk the whole list with
        /// <see cref="ArmadaPaging.ReadWholeAsync{T, TQuery}"/>.
        /// </summary>
        /// <param name="query">Position and page size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<Credential>?> ListAsync(PagedQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            return _Transport.GetAsync<EnumerationResult<Credential>>("/api/v1/credentials" + PagingArguments.Querystring(query), null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/enumerate: one page of the credentials visible to the caller, bearer tokens redacted, with the total.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<Credential>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Credential>>("/api/v1/credentials/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// Dashboard <c>createCredential</c>: POST '/api/v1/credentials'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createCredential")]
        public Task<Credential?> CreateAsync(Credential data, CancellationToken token = default)
        {
            return _Transport.PostAsync<Credential>("/api/v1/credentials", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateCredential</c>: PUT `/api/v1/credentials/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateCredential")]
        public Task<Credential?> UpdateAsync(string id, Credential data, CancellationToken token = default)
        {
            return _Transport.PutAsync<Credential>($"/api/v1/credentials/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteCredential</c>: DEL `/api/v1/credentials/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteCredential")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/credentials/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/credentials/{id}/approvals: the kinds of approval lent to a token.
        /// </summary>
        /// <param name="id">Credential id (crd_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lent approvals.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCredentialApprovals")]
        public Task<LentApprovals?> GetApprovalsAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<LentApprovals>($"/api/v1/credentials/{ArmadaQueryString.Escape(id)}/approvals", null, token);
        }

        /// <summary>
        /// PUT /api/v1/credentials/{id}/approvals: replace the kinds of approval lent to a token of one's own. It takes a
        /// session that a person signed in to.
        /// </summary>
        /// <param name="id">Credential id (crd_ prefix).</param>
        /// <param name="approvals">The kinds. An empty list takes every kind back.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lent approvals.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (403 with PersonOnly for a token), timeout, or transport failure.</exception>
        [DashboardExport("updateCredentialApprovals")]
        public Task<LentApprovals?> UpdateApprovalsAsync(string id, LentApprovals approvals, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approvals);
            return _Transport.PutAsync<LentApprovals>($"/api/v1/credentials/{ArmadaQueryString.Escape(id)}/approvals", approvals, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/harbor: create the credential of one Harbor. Needs an elevated session.
        /// </summary>
        /// <param name="request">Owner, name and expiry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createHarborCredential")]
        public Task<Credential?> CreateHarborAsync(CredentialIssueRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<Credential>("/api/v1/credentials/harbor", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/harness: create a token for the Armada tools of an agent harness. Needs an elevated session.
        /// </summary>
        /// <param name="request">Owner, name and expiry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createHarnessCredential")]
        public Task<Credential?> CreateHarnessAsync(CredentialIssueRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<Credential>("/api/v1/credentials/harness", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/provisioning: create the credential of a hosted Admiral's sign-up service. Needs an elevated session.
        /// </summary>
        /// <param name="request">Owner, name and expiry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createProvisioningCredential")]
        public Task<Credential?> CreateProvisioningAsync(CredentialIssueRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<Credential>("/api/v1/credentials/provisioning", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/enrollment-codes: create a code that is exchanged once for a token. Needs an elevated session.
        /// </summary>
        /// <param name="request">What the code yields.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createEnrollmentCode")]
        public Task<OneTimeCode?> CreateEnrollmentCodeAsync(CredentialIssueRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<OneTimeCode>("/api/v1/credentials/enrollment-codes", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/enroll: exchange an enrollment code for its token. Needs no credential.
        /// </summary>
        /// <param name="request">The code.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enroll")]
        public Task<Credential?> EnrollAsync(EnrollRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<Credential>("/api/v1/credentials/enroll", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/{id}/rotate: replace the value of a token. Needs an elevated session.
        /// </summary>
        /// <param name="id">Credential id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("rotateCredential")]
        public Task<Credential?> RotateAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<Credential>($"/api/v1/credentials/{ArmadaQueryString.Escape(id)}/rotate", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/rotate-issued-before-upgrade: replace every token a 1.x release issued. Needs an elevated
        /// session of a tenant administrator.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("rotateCredentialsIssuedBeforeUpgrade")]
        public Task<CredentialRotation?> RotateIssuedBeforeUpgradeAsync(CancellationToken token = default)
        {
            return _Transport.PostAsync<CredentialRotation>("/api/v1/credentials/rotate-issued-before-upgrade", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/credentials/{id}/reveal: read the value of a stored token. Needs an elevated session of a tenant administrator.
        /// </summary>
        /// <param name="id">Credential id.</param>
        /// <param name="reason">Why the value is needed. It is recorded.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revealCredential")]
        public Task<RevealedCredential?> RevealAsync(string id, string reason, CancellationToken token = default)
        {
            return _Transport.PostAsync<RevealedCredential>($"/api/v1/credentials/{ArmadaQueryString.Escape(id)}/reveal", new RevealRequest { Reason = reason }, null, token);
        }

        /// <summary>
        /// GET /api/v1/reveals: who revealed which token, newest first.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listReveals")]
        public Task<EnumerationResult<Reveal>?> ListRevealsAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Reveal>>("/api/v1/reveals", null, token);
        }

        /// <summary>
        /// POST /api/v1/reveals/enumerate: one page of who revealed which token.
        /// </summary>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<Reveal>?> EnumerateRevealsAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Reveal>>("/api/v1/reveals/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        #endregion
    }
}
