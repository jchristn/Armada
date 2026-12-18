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
    /// Objectives API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class ObjectivesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ObjectivesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listObjectives</c>: GET `/api/v1/objectives${buildObjectiveQuery(params)}`.
        /// </summary>
        /// <param name="query">query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listObjectives")]
        public Task<EnumerationResult<Objective>?> ListAsync(ObjectiveQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Objective>>($"/api/v1/objectives{ArmadaQueryString.FromObject(query)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateObjectives</c>: POST '/api/v1/objectives/enumerate'.
        /// </summary>
        /// <param name="query">query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateObjectives")]
        public Task<EnumerationResult<Objective>?> EnumerateAsync(ObjectiveQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Objective>>("/api/v1/objectives/enumerate", query, null, token);
        }

        /// <summary>
        /// Dashboard <c>reorderObjectives</c>: POST '/api/v1/objectives/reorder'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("reorderObjectives")]
        public Task<ObjectiveReorderResult?> ReorderAsync(ObjectiveReorderRequest data, CancellationToken token = default)
        {
            return _Transport.PostAsync<ObjectiveReorderResult>("/api/v1/objectives/reorder", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>getObjective</c>: GET `/api/v1/objectives/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getObjective")]
        public Task<Objective?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Objective>($"/api/v1/objectives/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>createObjective</c>: POST '/api/v1/objectives'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createObjective")]
        public Task<Objective?> CreateAsync(ObjectiveUpsertRequest data, CancellationToken token = default)
        {
            return _Transport.PostAsync<Objective>("/api/v1/objectives", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateObjective</c>: PUT `/api/v1/objectives/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateObjective")]
        public Task<Objective?> UpdateAsync(string id, ObjectiveUpsertRequest data, CancellationToken token = default)
        {
            return _Transport.PutAsync<Objective>($"/api/v1/objectives/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteObjective</c>: DEL `/api/v1/objectives/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteObjective")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/objectives/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>importObjectiveFromGitHub</c>: POST '/api/v1/objectives/import/github'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("importObjectiveFromGitHub")]
        public Task<Objective?> ImportFromGitHubAsync(GitHubObjectiveImportRequest data, CancellationToken token = default)
        {
            return _Transport.PostAsync<Objective>("/api/v1/objectives/import/github", data, null, token);
        }

        #endregion
    }
}
