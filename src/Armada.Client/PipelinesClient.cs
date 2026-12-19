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
    /// Pipelines API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class PipelinesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal PipelinesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listPipelines</c>: GET `/api/v1/pipelines${buildQuery(params)}`.
        /// </summary>
        /// <param name="query">query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listPipelines")]
        public Task<EnumerationResult<Pipeline>?> ListAsync(ArmadaPageQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Pipeline>>($"/api/v1/pipelines{ArmadaQueryString.FromPage(query)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>getPipeline</c>: GET `/api/v1/pipelines/${encodeURIComponent(name)}`.
        /// </summary>
        /// <param name="name">name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getPipeline")]
        public Task<Pipeline?> GetAsync(string name, CancellationToken token = default)
        {
            return _Transport.GetAsync<Pipeline>($"/api/v1/pipelines/{ArmadaQueryString.Escape(name)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>createPipeline</c>: POST '/api/v1/pipelines'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createPipeline")]
        public Task<Pipeline?> CreateAsync(Pipeline data, CancellationToken token = default)
        {
            return _Transport.PostAsync<Pipeline>("/api/v1/pipelines", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updatePipeline</c>: PUT `/api/v1/pipelines/${encodeURIComponent(name)}`.
        /// </summary>
        /// <param name="name">name.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updatePipeline")]
        public Task<Pipeline?> UpdateAsync(string name, Pipeline data, CancellationToken token = default)
        {
            return _Transport.PutAsync<Pipeline>($"/api/v1/pipelines/{ArmadaQueryString.Escape(name)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>deletePipeline</c>: DEL `/api/v1/pipelines/${encodeURIComponent(name)}`.
        /// </summary>
        /// <param name="name">name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deletePipeline")]
        public Task DeleteAsync(string name, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/pipelines/{ArmadaQueryString.Escape(name)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/pipelines/{name}/resolution/preview: who would do each stage if the pipeline were dispatched now, and why.
        /// </summary>
        /// <param name="name">Pipeline name or id.</param>
        /// <param name="request">Whose dispatch, and what it assigns, or null for the caller's.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Who does each stage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewStageResolution")]
        public Task<StageResolutionPreview?> PreviewResolutionAsync(string name, StageResolutionPreviewRequest? request = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            return _Transport.PostAsync<StageResolutionPreview>($"/api/v1/pipelines/{ArmadaQueryString.Escape(name)}/resolution/preview", request ?? new StageResolutionPreviewRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/pipelines/compose: check a stage list against the composition policy and store it for one voyage.
        /// </summary>
        /// <param name="request">Stages, in order.</param>
        /// <param name="preview">True to check without storing.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The composed pipeline, whose id dispatches the voyage, and the objections of a preview.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("composePipeline")]
        public Task<PipelineComposition?> ComposeAsync(PipelineComposeRequest request, bool preview = false, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<PipelineComposition>("/api/v1/pipelines/compose" + (preview ? "?preview=true" : ""), request, null, token);
        }

        /// <summary>
        /// POST /api/v1/pipelines/suggest: rank pipelines for a piece of work by their record on similar work.
        /// </summary>
        /// <param name="request">The work: a title, a description, or both.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Pipelines, best first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("suggestPipelines")]
        public Task<PipelineSuggestions?> SuggestAsync(PipelineSuggestRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<PipelineSuggestions>("/api/v1/pipelines/suggest", request, null, token);
        }

        #endregion
    }
}
