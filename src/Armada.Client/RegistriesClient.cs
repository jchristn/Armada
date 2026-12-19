namespace Armada.Client
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// Package registries and the publish intents held there (AG-8.9, AG-8.13). No call returns a key.
    /// </summary>
    public sealed class RegistriesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal RegistriesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/registries/enumerate: One page of the package registries, with their packages and how each key stands.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listRegistries")]
        public Task<EnumerationResult<PackageRegistry>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<PackageRegistry>>("/api/v1/registries/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/registries/{id}: One registry.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getRegistry")]
        public Task<PackageRegistry?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<PackageRegistry>($"/api/v1/registries/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/registries: Add a registry. Tenant admins. The key is named by its secret and never sent here.
        /// </summary>
        /// <param name="registry">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createRegistry")]
        public Task<PackageRegistry?> CreateAsync(PackageRegistry registry, CancellationToken token = default)
        {
            return _Transport.PostAsync<PackageRegistry>("/api/v1/registries", registry, null, token);
        }

        /// <summary>
        /// PUT /api/v1/registries/{id}: Replace a registry and its packages. Tenant admins.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="registry">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateRegistry")]
        public Task<PackageRegistry?> UpdateAsync(string id, PackageRegistry registry, CancellationToken token = default)
        {
            return _Transport.PutAsync<PackageRegistry>($"/api/v1/registries/{ArmadaQueryString.Escape(id)}", registry, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/registries/{id}: Remove a registry from Armada. Tenant admins. What was published stays.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteRegistry")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/registries/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/registries/{id}/probe: Ask a registry whether it holds a version of a package. Pushes nothing.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">The request, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("probeRegistry")]
        public Task<RegistryProbeResult?> ProbeAsync(string id, RegistryProbeRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<RegistryProbeResult>($"/api/v1/registries/{ArmadaQueryString.Escape(id)}/probe", request ?? new RegistryProbeRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/publish-intents/enumerate: One page of publish intents: which release holds which version where.
        /// </summary>
        /// <param name="releaseId">Only those of one release, or null for all.</param>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listPublishIntents")]
        public Task<EnumerationResult<PublishIntent>?> ListIntentsAsync(string? releaseId = null, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<PublishIntent>>("/api/v1/publish-intents/enumerate" + (releaseId == null ? "" : "?releaseId=" + ArmadaQueryString.Escape(releaseId)), query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/publish-intents/{id}: One publish intent with its parts.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getPublishIntent")]
        public Task<PublishIntent?> GetIntentAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<PublishIntent>($"/api/v1/publish-intents/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/publish-intents/{id}/abandon: Free a version that a stopped release claimed and never pushed.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">The request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("abandonPublishIntent")]
        public Task<PublishIntent?> AbandonIntentAsync(string id, PublishIntentAbandonRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<PublishIntent>($"/api/v1/publish-intents/{ArmadaQueryString.Escape(id)}/abandon", request, null, token);
        }

        #endregion
    }
}
