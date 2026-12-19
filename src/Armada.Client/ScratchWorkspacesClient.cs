namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Scratch workspaces (AG-6.8): the directories of missions that need files and no repository.
    /// </summary>
    public sealed class ScratchWorkspacesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ScratchWorkspacesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/scratch-workspaces/enumerate: one page of scratch workspaces, newest first.
        /// </summary>
        /// <param name="query">Paging and filters (Status, MissionId, VoyageId, Employee, created dates), or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateScratchWorkspaces")]
        public Task<EnumerationResult<ScratchWorkspace>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ScratchWorkspace>>("/api/v1/scratch-workspaces/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/scratch-workspaces: the first page of scratch workspaces.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listScratchWorkspaces")]
        public Task<EnumerationResult<ScratchWorkspace>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<ScratchWorkspace>>("/api/v1/scratch-workspaces", null, token);
        }

        /// <summary>
        /// GET /api/v1/scratch-workspaces/{id}: one scratch workspace.
        /// </summary>
        /// <param name="id">Scratch workspace id (swk_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getScratchWorkspace")]
        public Task<ScratchWorkspace?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ScratchWorkspace>($"/api/v1/scratch-workspaces/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/scratch-workspaces/{id}/clean: delete its directory now. Its owner or an administrator; 409 while its mission runs.
        /// </summary>
        /// <param name="id">Scratch workspace id (swk_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The cleaned workspace.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("cleanScratchWorkspace")]
        public Task<ScratchWorkspace?> CleanAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<ScratchWorkspace>($"/api/v1/scratch-workspaces/{ArmadaQueryString.Escape(id)}/clean", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/workspace/scratch/{id}/tree: one page of one directory.
        /// </summary>
        /// <param name="id">Scratch workspace id (swk_ prefix).</param>
        /// <param name="path">Directory inside the workspace, or null for its root.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The listing.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getScratchTree")]
        public Task<WorkspaceTreeResult?> GetTreeAsync(string id, string? path = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<WorkspaceTreeResult>($"/api/v1/workspace/scratch/{ArmadaQueryString.Escape(id)}/tree" + (path == null ? "" : "?path=" + ArmadaQueryString.Escape(path)), null, token);
        }

        /// <summary>
        /// GET /api/v1/workspace/scratch/{id}/file: one file.
        /// </summary>
        /// <param name="id">Scratch workspace id (swk_ prefix).</param>
        /// <param name="path">File inside the workspace.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The file.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getScratchFile")]
        public Task<WorkspaceFileResponse?> GetFileAsync(string id, string path, CancellationToken token = default)
        {
            return _Transport.GetAsync<WorkspaceFileResponse>($"/api/v1/workspace/scratch/{ArmadaQueryString.Escape(id)}/file?path={ArmadaQueryString.Escape(path)}", null, token);
        }

        /// <summary>
        /// PUT /api/v1/workspace/scratch/{id}/file: save one text file. The owner of the workspace or an administrator.
        /// </summary>
        /// <param name="id">Scratch workspace id (swk_ prefix).</param>
        /// <param name="request">The file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("saveScratchFile")]
        public Task<WorkspaceSaveResult?> SaveFileAsync(string id, WorkspaceSaveRequest request, CancellationToken token = default)
        {
            return _Transport.PutAsync<WorkspaceSaveResult>($"/api/v1/workspace/scratch/{ArmadaQueryString.Escape(id)}/file", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/workspace/scratch/{id}/search: matches in its text files.
        /// </summary>
        /// <param name="id">Scratch workspace id (swk_ prefix).</param>
        /// <param name="text">Text to find.</param>
        /// <param name="maxResults">Most matches.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The matches.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("searchScratchWorkspace")]
        public Task<WorkspaceSearchResult?> SearchAsync(string id, string text, int maxResults = 200, CancellationToken token = default)
        {
            return _Transport.GetAsync<WorkspaceSearchResult>($"/api/v1/workspace/scratch/{ArmadaQueryString.Escape(id)}/search?q={ArmadaQueryString.Escape(text)}&maxResults={maxResults}", null, token);
        }

        #endregion
    }
}
