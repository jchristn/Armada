namespace Armada.Client
{
    using System;
    using System.Globalization;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Artifacts (AG-6.9): files a mission, a turn or a person stored that are not commits.
    /// </summary>
    public sealed class ArtifactsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ArtifactsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/artifacts/enumerate: one page of artifacts without their bytes, newest first.
        /// </summary>
        /// <param name="query">Paging and filters (MissionId, Employee, created dates), or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateArtifacts")]
        public Task<EnumerationResult<Artifact>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Artifact>>("/api/v1/artifacts/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/artifacts: the first page of artifacts, of one mission when it is named.
        /// </summary>
        /// <param name="missionId">Mission, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listArtifacts")]
        public Task<EnumerationResult<Artifact>?> ListAsync(string? missionId = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Artifact>>("/api/v1/artifacts" + (missionId == null ? "" : "?missionId=" + ArmadaQueryString.Escape(missionId)), null, token);
        }

        /// <summary>
        /// GET /api/v1/artifacts/{id}: the record and what it is attached to, without its bytes.
        /// </summary>
        /// <param name="id">Artifact id (atf_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getArtifact")]
        public Task<Artifact?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Artifact>($"/api/v1/artifacts/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/artifacts: store a file. A hit of the redactor is 400 SecretInContent and a size limit 409 StorageLimitExceeded.
        /// </summary>
        /// <param name="name">File name.</param>
        /// <param name="content">The bytes.</param>
        /// <param name="options">Media type, mission, attachment and retention, or null. Its name and content are not read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored artifact.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the name or the content is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("uploadArtifact")]
        public async Task<Artifact?> UploadAsync(string name, byte[] content, ArtifactPutRequest? options = null, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            if (content == null) throw new ArgumentNullException(nameof(content));
            using (MultipartFormDataContent form = new MultipartFormDataContent())
            {
                form.Add(new StringContent(name), "Name");
                if (!String.IsNullOrEmpty(options?.MediaType)) form.Add(new StringContent(options.MediaType), "MediaType");
                if (!String.IsNullOrEmpty(options?.MissionId)) form.Add(new StringContent(options.MissionId), "MissionId");
                if (options?.AttachTo != null) form.Add(new StringContent(options.AttachTo.Value.ToString()), "AttachTo");
                if (!String.IsNullOrEmpty(options?.AttachToId)) form.Add(new StringContent(options.AttachToId), "AttachToId");
                if (options?.RetentionDays != null) form.Add(new StringContent(options.RetentionDays.Value.ToString(CultureInfo.InvariantCulture)), "RetentionDays");
                form.Add(new ByteArrayContent(content), "file", "upload");
                using (HttpResponseMessage response = await _Transport.SendRawAsync(HttpMethod.Post, "/api/v1/artifacts", form, null, 600000, token).ConfigureAwait(false))
                {
                    string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                    ThrowIfFailed(response, "POST", "/api/v1/artifacts", text);
                    return ArmadaJson.Deserialize<Artifact>(text);
                }
            }
        }

        /// <summary>
        /// GET /api/v1/artifacts/{id}/content: the bytes.
        /// </summary>
        /// <param name="id">Artifact id (atf_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The bytes.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("downloadArtifact")]
        public async Task<byte[]> DownloadAsync(string id, CancellationToken token = default)
        {
            string path = $"/api/v1/artifacts/{ArmadaQueryString.Escape(id)}/content";
            using (HttpResponseMessage response = await _Transport.SendRawAsync(HttpMethod.Get, path, null, null, 600000, token).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode) ThrowIfFailed(response, "GET", path, await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                return await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// POST /api/v1/artifacts/{id}/attachments: attach an artifact to a mission, turn, report, finding or A2A file part.
        /// </summary>
        /// <param name="id">Artifact id (atf_ prefix).</param>
        /// <param name="kind">What to attach it to.</param>
        /// <param name="targetId">Id of it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact with its attachments.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("attachArtifact")]
        public Task<Artifact?> AttachAsync(string id, ArtifactAttachmentKindEnum kind, string targetId, CancellationToken token = default)
        {
            return _Transport.PostAsync<Artifact>($"/api/v1/artifacts/{ArmadaQueryString.Escape(id)}/attachments", new ArtifactAttachRequest { Kind = kind, TargetId = targetId }, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/artifacts/{id}: delete the record and the bytes.
        /// </summary>
        /// <param name="id">Artifact id (atf_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteArtifact")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/artifacts/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        #endregion

        #region Private-Methods

        private void ThrowIfFailed(HttpResponseMessage response, string method, string path, string text)
        {
            if (response.IsSuccessStatusCode) return;
            ArmadaApiException ex = ArmadaTransport.BuildException(method, path, "", response, text);
            if (ex.IsUnauthorized) _Transport.RaiseUnauthorized(ex);
            throw ex;
        }

        #endregion
    }
}
