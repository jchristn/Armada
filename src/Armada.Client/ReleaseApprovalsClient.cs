namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// Release approvals: which version a release gets, and whether it is withdrawn (AG-8.11, AG-8.15).
    /// </summary>
    public sealed class ReleaseApprovalsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ReleaseApprovalsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/release-approvals/enumerate: One page of release approvals, newest first. Status filters by state.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listReleaseApprovals")]
        public Task<EnumerationResult<ReleaseApproval>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ReleaseApproval>>("/api/v1/release-approvals/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/release-approvals/{id}: One release approval.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getReleaseApproval")]
        public Task<ReleaseApproval?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ReleaseApproval>($"/api/v1/release-approvals/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/release-approvals/{id}/approve: Approve a version or a withdrawal. A person's act from an elevated session; 409 when more landed since.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="answer">The request, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("approveRelease")]
        public Task<ReleaseApproval?> ApproveAsync(string id, ReleaseAnswerRequest? answer = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseApproval>($"/api/v1/release-approvals/{ArmadaQueryString.Escape(id)}/approve", answer ?? new ReleaseAnswerRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/release-approvals/{id}/reject: Say no to a version or a withdrawal.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="answer">The request, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("rejectRelease")]
        public Task<ReleaseApproval?> RejectAsync(string id, ReleaseAnswerRequest? answer = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseApproval>($"/api/v1/release-approvals/{ArmadaQueryString.Escape(id)}/reject", answer ?? new ReleaseAnswerRequest(), null, token);
        }

        #endregion
    }
}
