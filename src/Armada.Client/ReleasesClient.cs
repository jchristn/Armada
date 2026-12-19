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
    using Armada.Core.Models;

    /// <summary>
    /// Releases API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class ReleasesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ReleasesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listReleases</c>: GET `/api/v1/releases${buildReleaseQuery(params)}`.
        /// </summary>
        /// <param name="query">query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listReleases")]
        public Task<EnumerationResult<Release>?> ListAsync(ReleaseQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Release>>($"/api/v1/releases{ArmadaQueryString.FromObject(query)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateReleases</c>: POST '/api/v1/releases/enumerate'.
        /// </summary>
        /// <param name="query">query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateReleases")]
        public Task<EnumerationResult<Release>?> EnumerateAsync(ReleaseQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Release>>("/api/v1/releases/enumerate", query, null, token);
        }

        /// <summary>
        /// Dashboard <c>getRelease</c>: GET `/api/v1/releases/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getRelease")]
        public Task<Release?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Release>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>createRelease</c>: POST '/api/v1/releases'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createRelease")]
        public Task<Release?> CreateAsync(ReleaseUpsertRequest data, CancellationToken token = default)
        {
            return _Transport.PostAsync<Release>("/api/v1/releases", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateRelease</c>: PUT `/api/v1/releases/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateRelease")]
        public Task<Release?> UpdateAsync(string id, ReleaseUpsertRequest data, CancellationToken token = default)
        {
            return _Transport.PutAsync<Release>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>refreshRelease</c>: POST `/api/v1/releases/${encodeURIComponent(id)}/refresh`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("refreshRelease")]
        public Task<Release?> RefreshAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<Release>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/refresh", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteRelease</c>: DEL `/api/v1/releases/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteRelease")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/releases/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>getReleaseGitHubPullRequests</c>: POST `/api/v1/releases/{id}/github/pull-requests/enumerate`. One page
        /// of the release's pull requests (only that page is read from GitHub), with the total.
        /// </summary>
        /// <param name="id">Release id.</param>
        /// <param name="query">Paging, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getReleaseGitHubPullRequests")]
        public Task<EnumerationResult<GitHubPullRequestDetail>?> GetGitHubPullRequestsAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<GitHubPullRequestDetail>>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/github/pull-requests/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// POST /api/v1/propagations/enumerate: one page of the updates that releases opened, or those of one release.
        /// </summary>
        /// <param name="releaseId">Only those of one release, or null for all.</param>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listPropagations")]
        public Task<EnumerationResult<Propagation>?> ListPropagationsAsync(string? releaseId = null, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Propagation>>("/api/v1/propagations/enumerate" + (releaseId == null ? "" : "?releaseId=" + ArmadaQueryString.Escape(releaseId)), query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/propagations/{propagationId}: a propagation with its targets.
        /// </summary>
        /// <param name="propagationId">Propagation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getPropagation")]
        public Task<Propagation?> GetPropagationAsync(string propagationId, CancellationToken token = default)
        {
            return _Transport.GetAsync<Propagation>($"/api/v1/propagations/{ArmadaQueryString.Escape(propagationId)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/propagations/{propagationId}/settle: say that the repositories left for a person are taken care of.
        /// </summary>
        /// <param name="propagationId">Propagation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The propagation.</returns>
        /// <exception cref="ArmadaApiException">Thrown when the Admiral answers with an error.</exception>
        [DashboardExport("settlePropagation")]
        public Task<Propagation?> SettlePropagationAsync(string propagationId, CancellationToken token = default)
        {
            return _Transport.PostAsync<Propagation>($"/api/v1/propagations/{ArmadaQueryString.Escape(propagationId)}/settle", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/propagations: open the updates of the repositories that use a shipped release. Tenant admins.
        /// </summary>
        /// <param name="request">The release, and its packages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("openDependentUpdates")]
        public Task<Propagation?> OpenDependentUpdatesAsync(PropagationOpenRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<Propagation>("/api/v1/propagations", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/outward-posts/enumerate: one page of the posts made where outsiders read, or those of one release.
        /// </summary>
        /// <param name="releaseId">Only those of one release, or null for all.</param>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listOutwardPosts")]
        public Task<EnumerationResult<OutwardPost>?> ListOutwardPostsAsync(string? releaseId = null, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<OutwardPost>>("/api/v1/outward-posts/enumerate" + (releaseId == null ? "" : "?releaseId=" + ArmadaQueryString.Escape(releaseId)), query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/outward-posts/{postId}: the record of one outward post.
        /// </summary>
        /// <param name="postId">Post id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getOutwardPost")]
        public Task<OutwardPost?> GetOutwardPostAsync(string postId, CancellationToken token = default)
        {
            return _Transport.GetAsync<OutwardPost>($"/api/v1/outward-posts/{ArmadaQueryString.Escape(postId)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/outward-posts: post where outsiders read. The answer's state says whether it was made. Tenant admins.
        /// </summary>
        /// <param name="request">What and where.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("postOutward")]
        public Task<OutwardPost?> PostOutwardAsync(OutwardPostRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<OutwardPost>("/api/v1/outward-posts", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/releases/{id}/workflow: the workflow that publishes a release.
        /// </summary>
        /// <param name="id">Release id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getReleaseWorkflow")]
        public Task<ReleaseWorkflow?> GetWorkflowAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ReleaseWorkflow>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/workflow", null, token);
        }

        /// <summary>
        /// POST /api/v1/releases/{id}/workflow: start the workflow that publishes an approved release. Tenant admins.
        /// </summary>
        /// <param name="id">Release id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("startReleaseWorkflow")]
        public Task<ReleaseWorkflow?> StartWorkflowAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseWorkflow>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/workflow", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/releases/{id}/audit: who approved, built, verified and published a release, with every outward post made for it.
        /// </summary>
        /// <param name="id">Release id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getReleaseAudit")]
        public Task<ReleaseAudit?> GetAuditAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ReleaseAudit>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/audit", null, token);
        }

        /// <summary>
        /// POST /api/v1/releases/preview: What a release of a vessel would do. Starts nothing.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewRelease")]
        public Task<ReleasePreview?> PreviewAsync(ReleaseStartRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleasePreview>("/api/v1/releases/preview", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/releases/start: Run the release pipeline for a vessel. A person's act.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("startRelease")]
        public Task<ReleaseRun?> StartAsync(ReleaseStartRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseRun>("/api/v1/releases/start", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/releases/{id}/run: How a release that runs in the pipeline stands.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getReleaseRun")]
        public Task<ReleaseRun?> GetRunAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ReleaseRun>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/run", null, token);
        }

        /// <summary>
        /// POST /api/v1/releases/{id}/version: Propose another version while the release waits for its approval.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("proposeReleaseVersion")]
        public Task<ReleaseRun?> ProposeVersionAsync(string id, ReleaseVersionProposalRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseRun>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/version", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/releases/{id}/retry: Go on with a release that stopped.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">The request, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("retryRelease")]
        public Task<ReleaseRun?> RetryAsync(string id, ReleaseResumeRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseRun>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/retry", request ?? new ReleaseResumeRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/releases/{id}/cancel: End a release. What is published stays.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("cancelRelease")]
        public Task<ReleaseRun?> CancelAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseRun>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/cancel", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/releases/{id}/withdraw: Propose to withdraw a published release. A person decides.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("withdrawRelease")]
        public Task<ReleaseApproval?> WithdrawAsync(string id, ReleaseWithdrawRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<ReleaseApproval>($"/api/v1/releases/{ArmadaQueryString.Escape(id)}/withdraw", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/vessels/{id}/release-settings: How a vessel is released.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getVesselReleaseSettings")]
        public Task<VesselReleaseSettings?> GetVesselSettingsAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<VesselReleaseSettings>($"/api/v1/vessels/{ArmadaQueryString.Escape(id)}/release-settings", null, token);
        }

        /// <summary>
        /// PUT /api/v1/vessels/{id}/release-settings: Change how a vessel is released. Tenant admins.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="settings">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateVesselReleaseSettings")]
        public Task<VesselReleaseSettings?> UpdateVesselSettingsAsync(string id, VesselReleaseSettings settings, CancellationToken token = default)
        {
            return _Transport.PutAsync<VesselReleaseSettings>($"/api/v1/vessels/{ArmadaQueryString.Escape(id)}/release-settings", settings, null, token);
        }

        /// <summary>
        /// GET /api/v1/objectives/{id}/versions: The versions an objective may write.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listObjectiveVersions")]
        public Task<List<ObjectiveVersionApproval>?> ListObjectiveVersionsAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<List<ObjectiveVersionApproval>>($"/api/v1/objectives/{ArmadaQueryString.Escape(id)}/versions", null, token);
        }

        /// <summary>
        /// POST /api/v1/objectives/{id}/versions: Let an objective write a version. A person's act from an elevated session.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("approveObjectiveVersion")]
        public Task<ObjectiveVersionApproval?> ApproveObjectiveVersionAsync(string id, ObjectiveVersionRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<ObjectiveVersionApproval>($"/api/v1/objectives/{ArmadaQueryString.Escape(id)}/versions", request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/objectives/{id}/versions/{version}: Take back a version of an objective.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="version">Version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revokeObjectiveVersion")]
        public Task RevokeObjectiveVersionAsync(string id, string version, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/objectives/{ArmadaQueryString.Escape(id)}/versions/{ArmadaQueryString.Escape(version)}", null, null, token);
        }

        #endregion
    }
}
