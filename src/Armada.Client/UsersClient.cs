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
    /// Users API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class UsersClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal UsersClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listUsers</c>: GET '/api/v1/users'.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listUsers")]
        public Task<EnumerationResult<UserMaster>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<UserMaster>>("/api/v1/users", null, token);
        }

        /// <summary>
        /// GET /api/v1/users: the page the query names. Walk the whole list with
        /// <see cref="ArmadaPaging.ReadWholeAsync{T, TQuery}"/>.
        /// </summary>
        /// <param name="query">Position and page size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<UserMaster>?> ListAsync(PagedQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            return _Transport.GetAsync<EnumerationResult<UserMaster>>("/api/v1/users" + PagingArguments.Querystring(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/account-notices: changes that somebody outside a tenant made to the account of one of its
        /// administrators.
        /// </summary>
        /// <param name="unsentOnly">Only those whose emails were not sent yet.</param>
        /// <param name="query">Position and page size, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page, newest first.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<AccountNotice>?> ListAccountNoticesAsync(bool unsentOnly = false, PagedQuery? query = null, CancellationToken token = default)
        {
            string paging = PagingArguments.Querystring(query ?? new PagedQuery());
            if (unsentOnly) paging += (paging.Length == 0 ? "?" : "&") + "unsent=true";
            return _Transport.GetAsync<EnumerationResult<AccountNotice>>("/api/v1/account-notices" + paging, null, token);
        }

        /// <summary>
        /// POST /api/v1/account-notices/enumerate: as <see cref="ListAccountNoticesAsync"/>, with the paging in the body.
        /// </summary>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page, newest first.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateAccountNotices")]
        public Task<EnumerationResult<AccountNotice>?> EnumerateAccountNoticesAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<AccountNotice>>("/api/v1/account-notices/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// POST /api/v1/account-notices/{id}/sent: record that the emails of a notice were sent. Global admins and the
        /// sign-up service.
        /// </summary>
        /// <param name="id">Notice id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The notice.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("markAccountNoticeSent")]
        public Task<AccountNotice?> MarkAccountNoticeSentAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<AccountNotice>($"/api/v1/account-notices/{ArmadaQueryString.Escape(id)}/sent", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/users/enumerate: one page of the users visible to the caller, redacted, with the total.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<UserMaster>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<UserMaster>>("/api/v1/users/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// Dashboard <c>createUser</c>: POST '/api/v1/users'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createUser")]
        public Task<UserMaster?> CreateAsync(UserUpsertRequest data, CancellationToken token = default)
        {
            return _Transport.PostAsync<UserMaster>("/api/v1/users", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateUser</c>: PUT `/api/v1/users/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateUser")]
        public Task<UserMaster?> UpdateAsync(string id, UserUpsertRequest data, CancellationToken token = default)
        {
            return _Transport.PutAsync<UserMaster>($"/api/v1/users/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteUser</c>: DEL `/api/v1/users/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteUser")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/users/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        #endregion
    }
}
