namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing;
    using Armada.Server.OpenApi;
    using Armada.Server.Publishing;
    using Armada.Server.Responses;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of dependent updates, toolchains, outward posts, remote protection, release workflows and the release audit
    /// (AG-8.16 to AG-8.21, AG-8.24).
    /// </summary>
    public sealed class PublishingRoutes
    {
        #region Private-Members

        private const string _Tag = "Publishing";
        private readonly PublishingAccess _Access;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="access">What a caller may see and do.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public PublishingRoutes(PublishingAccess access, JsonSerializerOptions json)
        {
            _Access = access ?? throw new ArgumentNullException(nameof(access));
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

            Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return await handler(caller).ConfigureAwait(false);
                return caller.IsAuthenticated
                    ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                    : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
            };

            RegisterUpdates(app, authorized);
            RegisterHosts(app, authorized);
            RegisterPosts(app, authorized);
            RegisterReleases(app, authorized);
        }

        #endregion

        #region Private-Methods

        private void RegisterUpdates(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized)
        {
            app.Get("/api/v1/fleets/{id}/dependencies", req => authorized(req, async caller => Answer(req, await _Access.DependenciesAsync(caller, RouteParameters.Get(req, "id"), Query(req), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("List a fleet's dependencies").WithDescription("The packages that vessels of the fleet use and another vessel publishes, as the last scan of their manifests found them. InCycle marks two repositories that need each other.").WithParameter(Fleet()).WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<FleetDependency>>("One page")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/fleets/{id}/dependencies/enumerate", req => authorized(req, async caller => Answer(req, await _Access.DependenciesAsync(caller, RouteParameters.Get(req, "id"), EnumerationRequestReader.Read(req, _Json), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Enumerate a fleet's dependencies").WithDescription("The same list with paging in the JSON body (EnumerationQuery).").WithParameter(Fleet()).WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<FleetDependency>>("One page")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/fleets/{id}/dependencies/scan", req => authorized(req, async caller => Answer(req, await _Access.ScanAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Scan a fleet's manifests").WithDescription("Reads the project files, package.json, Python requirements and Dockerfile base images of every active vessel of the fleet at its default branch, and stores what each publishes and uses. Nothing is built or fetched. Unread names what could not be read.").WithParameter(Fleet()).WithResponse(200, OpenApiJson.For<FleetDependencyScanResult>("What the scan found")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/propagations", req => authorized(req, async caller => await _Access.PropagationsAsync(caller, Query(req), QueryValueReader.Read(req.Query, "releaseId"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("List propagations").WithDescription("The updates that releases opened in the repositories that use them, newest first, without their targets. status is a state.").WithPaging().WithParameter(Release(false)).WithResponse(200, OpenApiJson.For<EnumerationResult<Propagation>>("One page")));

            app.Post("/api/v1/propagations/enumerate", req => authorized(req, async caller => await _Access.PropagationsAsync(caller, EnumerationRequestReader.Read(req, _Json), QueryValueReader.Read(req.Query, "releaseId"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate propagations").WithDescription("The same list with paging and filters in the JSON body (EnumerationQuery).").WithParameter(Release(false)).WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<Propagation>>("One page")));

            app.Post("/api/v1/propagations", req => authorized(req, async caller => Answer(req, await _Access.OpenAsync(caller, Read<PropagationOpenRequest>(req), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Open dependent updates").WithDescription("Tenant admins. Opens the updates of the repositories that use what a shipped release published: in dependency order, in batches, all counted on one lineage root. Repositories that need each other, and those whose pipeline publishes, are left for a person. An update never releases its repository: that takes a release approval of its own. A release has one propagation, so asking again returns it.").WithRequestBody(OpenApiJson.BodyFor<PropagationOpenRequest>("The release", true)).WithResponse(201, OpenApiJson.For<Propagation>("The propagation")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The release has not shipped or has no usable version")));

            app.Get("/api/v1/propagations/{id}", req => authorized(req, async caller => Answer(req, await _Access.PropagationAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Get a propagation").WithDescription("A propagation with its targets: the order, the state of each update, and why one is left for a person.").WithParameter(OpenApiParameterMetadata.Path("id", "Propagation ID (pgn_ prefix)")).WithResponse(200, OpenApiJson.For<Propagation>("The propagation")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/propagations/{id}/settle", req => authorized(req, async caller => Answer(req, await _Access.SettleAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Settle what was left").WithDescription("A person says that the repositories a propagation left for them are taken care of. Their item leaves Needs You. No agent can call it.").WithParameter(OpenApiParameterMetadata.Path("id", "Propagation ID (pgn_ prefix)")).WithResponse(200, OpenApiJson.For<Propagation>("The propagation")).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private void RegisterHosts(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized)
        {
            app.Get("/api/v1/toolchains", req => authorized(req, async caller => await _Access.ToolchainsAsync(caller, Query(req), QueryValueReader.Read(req.Query, "hostId"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("List toolchains").WithDescription("The tools publishing relies on (dotnet, node, npm, docker and buildx, git, gh, python, twine) and their versions on each host, as each last answered.").WithPaging().WithParameter(Host()).WithResponse(200, OpenApiJson.For<EnumerationResult<HostToolchain>>("One page")));

            app.Post("/api/v1/toolchains/enumerate", req => authorized(req, async caller => await _Access.ToolchainsAsync(caller, EnumerationRequestReader.Read(req, _Json), QueryValueReader.Read(req.Query, "hostId"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate toolchains").WithDescription("The same list with paging in the JSON body (EnumerationQuery).").WithParameter(Host()).WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<HostToolchain>>("One page")));

            app.Post("/api/v1/toolchains/probe", req => authorized(req, async caller => await _Access.ProbeAsync(caller, req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Probe toolchains").WithDescription("Tenant admins. Asks every connected host for the versions of its tools now, and returns the first page of what they said. The hosts are asked by themselves every six hours.").WithResponse(200, OpenApiJson.For<EnumerationResult<HostToolchain>>("The first page")));

            app.Get("/api/v1/vessels/{id}/remote-protection", req => authorized(req, async caller => Answer(req, await _Access.ProtectionAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Read a vessel's remote protection").WithDescription("Asks GitHub whether anyone with push access can move the release branch, or move, delete or create a release tag. Findings says what is open and what to set. What cannot be read is Unknown, which is never ready to publish. Changes nothing on GitHub.").WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)")).WithResponse(200, OpenApiJson.For<RemoteProtection>("The protection")).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private void RegisterPosts(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized)
        {
            app.Get("/api/v1/outward-posts", req => authorized(req, async caller => await _Access.PostsAsync(caller, Query(req), QueryValueReader.Read(req.Query, "releaseId"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("List outward posts").WithDescription("Posts made where outsiders read, newest first: where, the text as it was sent, its hash, the link and who wrote it. status is a state.").WithPaging().WithParameter(Release(false)).WithResponse(200, OpenApiJson.For<EnumerationResult<OutwardPost>>("One page")));

            app.Post("/api/v1/outward-posts/enumerate", req => authorized(req, async caller => await _Access.PostsAsync(caller, EnumerationRequestReader.Read(req, _Json), QueryValueReader.Read(req.Query, "releaseId"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate outward posts").WithDescription("The same list with paging and filters in the JSON body (EnumerationQuery).").WithParameter(Release(false)).WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<OutwardPost>>("One page")));

            app.Post("/api/v1/outward-posts", req => authorized(req, async caller => Answer(req, await _Access.SendAsync(caller, Read<OutwardPostRequest>(req), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Post where outsiders read").WithDescription("Tenant admins. Comments on an issue or pull request, writes the notes of a release whose tag exists, or replies in a discussion, on the vessel's GitHub repository. The text passes the redactor first, and the post counts against the rate of its channel. The answer is the record: State says Posted, Failed, or Unconfirmed when GitHub gave no clear answer, and such a post is never sent again by itself.").WithRequestBody(OpenApiJson.BodyFor<OutwardPostRequest>("The post", true)).WithResponse(201, OpenApiJson.For<OutwardPost>("The record")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(429, OpenApiJson.For<ApiErrorResponse>("The rate of the channel is used")));

            app.Get("/api/v1/outward-posts/{id}", req => authorized(req, async caller => Answer(req, await _Access.PostAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Get an outward post").WithDescription("The record of one post.").WithParameter(OpenApiParameterMetadata.Path("id", "Outward post ID (" + Armada.Core.Constants.OutwardPostIdPrefix + " prefix)")).WithResponse(200, OpenApiJson.For<OutwardPost>("The record")).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private void RegisterReleases(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized)
        {
            app.Get("/api/v1/releases/{id}/workflow", req => authorized(req, async caller => Answer(req, await _Access.WorkflowAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Get a release's workflow").WithDescription("The workflow that publishes a release, where the vessel says a workflow does: its run, its state and the approval it rests on.").WithParameter(Release(true)).WithResponse(200, OpenApiJson.For<ReleaseWorkflow>("The workflow")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/releases/{id}/workflow", req => authorized(req, async caller => Answer(req, await _Access.StartWorkflowAsync(caller, null, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Start a release's workflow").WithDescription("Tenant admins. Starts the workflow that publishes, or pushes the tag that starts it, for exactly the version and commit a person approved. Pushing a tag that publishes is offered only where GitHub protects the release tags. Armada follows the run. Asking again for the same approval starts nothing twice.").WithParameter(Release(true)).WithResponse(201, OpenApiJson.For<ReleaseWorkflow>("The workflow")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Not approved, moved since the approval, or not protected")));

            app.Get("/api/v1/releases/{id}/audit", req => authorized(req, async caller => Answer(req, await _Access.AuditAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Get a release's audit record").WithDescription("Who approved the version, who built, verified and published it, under which grant, on which host, with which hashes, to which addresses, and every outward post made for it. Missing names what is not known. It holds names and hashes and never a secret value.").WithParameter(Release(true)).WithResponse(200, OpenApiJson.For<ReleaseAudit>("The record")).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private static OpenApiParameterMetadata Fleet()
        {
            return OpenApiParameterMetadata.Path("id", "Fleet ID (flt_ prefix)");
        }

        private static OpenApiParameterMetadata Host()
        {
            return OpenApiParameterMetadata.Query("hostId", "One host: admiral or a Harbor ID (hbr_ prefix)", false);
        }

        private static OpenApiParameterMetadata Release(bool path)
        {
            return path ? OpenApiParameterMetadata.Path("id", "Release ID (rel_ prefix)") : OpenApiParameterMetadata.Query("releaseId", "Only those of one release (rel_ prefix)", false);
        }

        private static EnumerationQuery Query(ApiRequest req)
        {
            EnumerationQuery query = new EnumerationQuery();
            query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
            return query;
        }

        private static object Answer<T>(ApiRequest req, PublishingOutcome<T> outcome) where T : class
        {
            if (outcome.Value != null)
            {
                req.Http.Response.StatusCode = outcome.Status;
                return outcome.Value;
            }

            ApiResultEnum error = outcome.Status == 404 ? ApiResultEnum.NotFound : outcome.Status == 409 || outcome.Status == 429 ? ApiResultEnum.Conflict : ApiResultEnum.BadRequest;
            return Error(req, outcome.Status, error, outcome.Message ?? "Not done");
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private T? Read<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(body, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
