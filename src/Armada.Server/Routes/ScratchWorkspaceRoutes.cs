namespace Armada.Server.Routes
{
    using System;
    using System.IO;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of scratch workspaces (AG-6.8): list, read and clean them, and browse one with the file browser of the
    /// vessel Workspace, read-only for anyone but its owner. The directory is always the one Armada recorded.
    /// </summary>
    public sealed class ScratchWorkspaceRoutes
    {
        #region Private-Members

        private const string _Tag = "Scratch workspaces";
        private const string _IdText = "Scratch workspace ID (swk_ prefix)";
        private readonly ScratchWorkspaceService _Scratch;
        private readonly IWorkspaceService _Files;
        private readonly VesselHostResolver _Hosts;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="scratch">Scratch workspaces.</param>
        /// <param name="files">File browser.</param>
        /// <param name="hosts">Finds the host that has a directory.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ScratchWorkspaceRoutes(ScratchWorkspaceService scratch, IWorkspaceService files, VesselHostResolver hosts, JsonSerializerOptions json)
        {
            _Scratch = scratch ?? throw new ArgumentNullException(nameof(scratch));
            _Files = files ?? throw new ArgumentNullException(nameof(files));
            _Hosts = hosts ?? throw new ArgumentNullException(nameof(hosts));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authenticates a request.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            Func<ApiRequest, Func<AuthContext, Task<object?>>, Task<object?>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                    return caller.IsAuthenticated
                        ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                        : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
                try
                {
                    return await handler(caller).ConfigureAwait(false);
                }
                catch (Exception ex) when (IsMapped(ex))
                {
                    return ToResponse(req, ex);
                }
            };

            app.Get("/api/v1/scratch-workspaces", req => authorized(req, async caller => await _Scratch.EnumerateAsync(caller, PageOf(req), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("List scratch workspaces").WithDescription("One page of scratch workspaces, newest first. Filters: status, missionId, voyageId, employee (an employee id), createdAfter, createdBefore.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<ScratchWorkspace>>("One page")));

            app.Post("/api/v1/scratch-workspaces/enumerate", req => authorized(req, async caller => await _Scratch.EnumerateAsync(caller, EnumerationRequestReader.Read(req, _Json), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate scratch workspaces").WithDescription("The list as a POST: paging and the same filters come from the JSON body (EnumerationQuery) or the querystring.").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and filters", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<ScratchWorkspace>>("One page")));

            app.Get("/api/v1/scratch-workspaces/{id}", req => authorized(req, async caller =>
                    await FindAsync(caller, req).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Get a scratch workspace").WithDescription("Its kind, host, size and limit, and when it expires.").WithParameter(OpenApiParameterMetadata.Path("id", _IdText)).WithResponse(200, OpenApiJson.For<ScratchWorkspace>("The workspace")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/scratch-workspaces/{id}/clean", req => authorized(req, async caller =>
                    await _Scratch.CleanAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Clean a scratch workspace").WithDescription("Deletes the directory now and marks the workspace Cleaned. Its owner or an administrator; 409 while its mission runs.").WithParameter(OpenApiParameterMetadata.Path("id", _IdText)).WithResponse(200, OpenApiJson.For<ScratchWorkspace>("The cleaned workspace")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Its mission runs")));

            app.Get("/api/v1/workspace/scratch/{id}/tree", req => authorized(req, async caller =>
                {
                    ScratchWorkspace workspace = await FindAsync(caller, req).ConfigureAwait(false);
                    return await _Files.GetTreeAsync(await HostAsync(workspace, req).ConfigureAwait(false), QueryValueReader.Read(req.Query, "path"), PageOf(req), req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag("Workspace").WithSummary("List one directory of a scratch workspace").WithDescription("The scratch form of the vessel tree route: one page of one directory, folders first.").WithParameter(OpenApiParameterMetadata.Path("id", _IdText)).WithParameter(OpenApiParameterMetadata.Query("path", "Optional directory inside the workspace", false)).WithPaging().WithResponse(200, OpenApiJson.For<WorkspaceTreeResult>("Directory listing")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/workspace/scratch/{id}/file", req => authorized(req, async caller =>
                {
                    ScratchWorkspace workspace = await FindAsync(caller, req).ConfigureAwait(false);
                    string path = QueryValueReader.Read(req.Query, "path") ?? throw new ArgumentException("path is required");
                    WorkspaceFileResponse file = await _Files.GetFileAsync(await HostAsync(workspace, req).ConfigureAwait(false), path, req.Http.Token).ConfigureAwait(false);
                    if (!ScratchWorkspaceService.IsOwner(caller, workspace)) file.IsEditable = false;
                    return file;
                }),
                api => api.WithTag("Workspace").WithSummary("Read one file of a scratch workspace").WithDescription("Content and metadata. IsEditable is false for anyone but the owner.").WithParameter(OpenApiParameterMetadata.Path("id", _IdText)).WithParameter(OpenApiParameterMetadata.Query("path", "File inside the workspace", true)).WithResponse(200, OpenApiJson.For<WorkspaceFileResponse>("The file")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/workspace/scratch/{id}/file", req => authorized(req, async caller =>
                {
                    ScratchWorkspace workspace = await FindAsync(caller, req).ConfigureAwait(false);
                    if (!ScratchWorkspaceService.IsOwner(caller, workspace)) throw new UnauthorizedAccessException("Only the owner of a scratch workspace or an administrator may change its files.");
                    WorkspaceSaveRequest save = ReadSave(req);
                    return await _Files.SaveFileAsync(await HostAsync(workspace, req).ConfigureAwait(false), save, req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag("Workspace").WithSummary("Save one file of a scratch workspace").WithDescription("Creates or replaces a text file. The workspace's owner or an administrator. ExpectedHash makes a change by someone else a 409.").WithParameter(OpenApiParameterMetadata.Path("id", _IdText)).WithRequestBody(OpenApiJson.BodyFor<WorkspaceSaveRequest>("The file", true)).WithResponse(200, OpenApiJson.For<WorkspaceSaveResult>("The saved file")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/workspace/scratch/{id}/search", req => authorized(req, async caller =>
                {
                    ScratchWorkspace workspace = await FindAsync(caller, req).ConfigureAwait(false);
                    string text = QueryValueReader.Read(req.Query, "q") ?? throw new ArgumentException("q is required");
                    int max = Int32.TryParse(QueryValueReader.Read(req.Query, "maxResults"), out int parsed) ? Math.Clamp(parsed, 1, 1000) : 200;
                    return await _Files.SearchAsync(await HostAsync(workspace, req).ConfigureAwait(false), text, max, req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag("Workspace").WithSummary("Search a scratch workspace").WithDescription("Searches text files and returns line-level matches.").WithParameter(OpenApiParameterMetadata.Path("id", _IdText)).WithParameter(OpenApiParameterMetadata.Query("q", "Search text", true)).WithParameter(OpenApiParameterMetadata.Query("maxResults", "Maximum number of matches to return", false)).WithResponse(200, OpenApiJson.For<WorkspaceSearchResult>("Matches")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion

        #region Private-Methods

        private async Task<ScratchWorkspace> FindAsync(AuthContext caller, ApiRequest req)
        {
            return await _Scratch.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw new FileNotFoundException("Scratch workspace not found");
        }

        private async Task<VesselHost> HostAsync(ScratchWorkspace workspace, ApiRequest req)
        {
            if (workspace.Status != ScratchWorkspaceStatusEnum.Ready || String.IsNullOrEmpty(workspace.Path))
                throw new FileNotFoundException("Scratch workspace " + workspace.Id + " has no directory (" + workspace.Status + ").");
            return await _Hosts.AtDirectoryAsync(WorkspaceVessel.For(workspace), workspace.HarborId, workspace.Path, req.Http.Token).ConfigureAwait(false);
        }

        private WorkspaceSaveRequest ReadSave(ApiRequest req)
        {
            try
            {
                return JsonSerializer.Deserialize<WorkspaceSaveRequest>(req.Http.Request.DataAsString ?? "", _Json) ?? throw new ArgumentException("A JSON body with Path and Content is required");
            }
            catch (JsonException ex)
            {
                throw new ArgumentException("The JSON body is not valid: " + ex.Message, ex);
            }
        }

        private static bool IsMapped(Exception ex)
        {
            return ex is FileNotFoundException || ex is DirectoryNotFoundException || ex is WorkspaceConflictException || RouteErrorMapper.IsMapped(ex);
        }

        private static ApiErrorResponse ToResponse(ApiRequest req, Exception ex)
        {
            if (ex is FileNotFoundException || ex is DirectoryNotFoundException) return Error(req, 404, ApiResultEnum.NotFound, ex.Message);
            if (ex is WorkspaceConflictException) return Error(req, 409, ApiResultEnum.Conflict, ex.Message);
            return RouteErrorMapper.ToResponse(req, ex, 409);
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private static EnumerationQuery PageOf(ApiRequest req)
        {
            EnumerationQuery query = new EnumerationQuery();
            query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
            return query;
        }

        #endregion
    }
}
