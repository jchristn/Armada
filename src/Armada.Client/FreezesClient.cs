namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Freeze API calls (<c>/api/v1/freezes</c>).
    /// </summary>
    public sealed class FreezesClient
    {
        #region Private-Members

        private const string Root = "/api/v1/freezes";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal FreezesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/freezes: hold an employee, subtree, lineage, tenant or the server. With Cancel the running work stops too.
        /// </summary>
        /// <param name="request">What to hold, and why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze with the work it holds.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createFreeze")]
        public Task<FreezeDetail?> CreateAsync(FreezeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<FreezeDetail>(Root, request, null, token);
        }

        /// <summary>
        /// POST /api/v1/freezes/preview: the work a freeze would hold and the running work that Cancel would stop.
        /// </summary>
        /// <param name="request">What to hold.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The work it would reach.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewFreeze")]
        public Task<FreezePreview?> PreviewAsync(FreezeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<FreezePreview>(Root + "/preview", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/freezes/enumerate: one page of freezes, newest first, released ones included.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateFreezes")]
        public Task<EnumerationResult<Freeze>?> EnumerateAsync(FreezeEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Freeze>>(Root + "/enumerate", query ?? new FreezeEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/freezes/{id}: a freeze with the work it holds.
        /// </summary>
        /// <param name="id">Freeze id (frz_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getFreeze")]
        public Task<FreezeDetail?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<FreezeDetail>(Item(id), null, token);
        }

        /// <summary>
        /// POST /api/v1/freezes/{id}/release: let the held work go. A run never may; a tenant admin or, for the server, a global admin.
        /// </summary>
        /// <param name="id">Freeze id (frz_ prefix).</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The released freeze.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("releaseFreeze")]
        public Task<Freeze?> ReleaseAsync(string id, string? reason = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<Freeze>(Item(id) + "/release", new FreezeReleaseRequest { Reason = reason }, null, token);
        }

        /// <summary>
        /// POST /api/v1/freezes/{id}/release: settle a guard's freeze of a lineage, with a higher limit or by closing the lineage.
        /// Takes a signed-in person.
        /// </summary>
        /// <param name="id">Freeze id (frz_ prefix).</param>
        /// <param name="request">The action, the limit and the reason.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The released freeze.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> or <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("settleFreeze")]
        public Task<Freeze?> SettleAsync(string id, FreezeReleaseRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Freeze>(Item(id) + "/release", request, null, token);
        }

        #endregion

        #region Private-Methods

        private static string Item(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return Root + "/" + ArmadaQueryString.Escape(id);
        }

        #endregion
    }
}
