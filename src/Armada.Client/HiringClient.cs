namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Hiring (AG-3.1): hire, preview a hire, and decide on hire requests.
    /// </summary>
    public sealed class HiringClient
    {
        #region Private-Members

        private const string Root = "/api/v1/hire-requests";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal HiringClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Hire an employee. A hire that became a hire request has Outcome Requested and its HireRequestId.
        /// </summary>
        /// <param name="request">The hire.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The hire.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        [DashboardExport("hireEmployee")]
        public Task<HireResult?> HireAsync(HireRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<HireResult>("/api/v1/employees/hire", request, null, token);
        }

        /// <summary>
        /// Preview a hire: the employee, the authority cut, the guards and the outcome. Creates nothing.
        /// </summary>
        /// <param name="request">The hire.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        [DashboardExport("previewHire")]
        public Task<HirePreview?> PreviewAsync(HireRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<HirePreview>("/api/v1/employees/hire/preview", request, null, token);
        }

        /// <summary>
        /// One page of the hire requests the caller may decide on.
        /// </summary>
        /// <param name="query">Paging and filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        [DashboardExport("enumerateHireRequests")]
        public Task<EnumerationResult<HireRequestRecord>?> EnumerateRequestsAsync(HireRequestEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<HireRequestRecord>>(Root + "/enumerate", query ?? new HireRequestEnumerateRequest(), null, token);
        }

        /// <summary>
        /// One hire request.
        /// </summary>
        /// <param name="id">Hire request id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The request.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        [DashboardExport("getHireRequest")]
        public Task<HireRequestRecord?> GetRequestAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<HireRequestRecord>(Item(id), null, token);
        }

        /// <summary>
        /// Approve a hire request, with the hire changed when answer.Hire is set.
        /// </summary>
        /// <param name="id">Hire request id.</param>
        /// <param name="answer">Changes and reason, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decided request.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        [DashboardExport("approveHireRequest")]
        public Task<HireRequestRecord?> ApproveRequestAsync(string id, HireRequestAnswer? answer = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<HireRequestRecord>(Item(id) + "/approve", answer ?? new HireRequestAnswer(), null, token);
        }

        /// <summary>
        /// Deny a hire request.
        /// </summary>
        /// <param name="id">Hire request id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decided request.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        [DashboardExport("denyHireRequest")]
        public Task<HireRequestRecord?> DenyRequestAsync(string id, string? reason = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<HireRequestRecord>(Item(id) + "/deny", new HireRequestAnswer { Reason = reason }, null, token);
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
