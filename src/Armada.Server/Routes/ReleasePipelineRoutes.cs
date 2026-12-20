namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Releases;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of publishing (AG-8.9 to AG-8.15): registries, the release pipeline, release approvals, publish intents,
    /// how a vessel is released, and the versions an objective may write. None returns a key.
    /// </summary>
    public sealed class ReleasePipelineRoutes
    {
        #region Private-Members

        private const string _Registries = "Registries";
        private const string _Releases = "Releases";
        private readonly ReleasePipelineService _Pipeline;
        private readonly ObjectiveService _Objectives;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="pipeline">The release pipeline.</param>
        /// <param name="objectives">Objectives.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ReleasePipelineRoutes(ReleasePipelineService pipeline, ObjectiveService objectives, JsonSerializerOptions json)
        {
            _Pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
            _Objectives = objectives ?? throw new ArgumentNullException(nameof(objectives));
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
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            };

            RegisterRegistries(app, authorized);
            RegisterReleases(app, authorized);
            RegisterApprovals(app, authorized);
            RegisterVersions(app, authorized);
        }

        #endregion

        #region Private-Methods

        private void RegisterRegistries(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object?>>, Task<object?>> authorized)
        {
            app.Get("/api/v1/registries", req => authorized(req, async caller => await _Pipeline.Parts.Registries.EnumerateAsync(caller, Query(req), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Registries).WithSummary("List registries").WithDescription("The package registries of the tenant, with the packages each takes and how its key stands. A key is named by its secret; its value is never returned.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<PackageRegistry>>("One page")));

            app.Post("/api/v1/registries/enumerate", req => authorized(req, async caller => await _Pipeline.Parts.Registries.EnumerateAsync(caller, EnumerationRequestReader.Read(req, _Json), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Registries).WithSummary("Enumerate registries").WithDescription("The same list with paging in the JSON body (EnumerationQuery).").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<PackageRegistry>>("One page")));

            app.Post("/api/v1/registries", req => authorized(req, async caller =>
                {
                    PackageRegistry created = await _Pipeline.Parts.Registries.CreateAsync(caller, Read<PackageRegistry>(req), req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return created;
                }),
                api => api.WithTag(_Registries).WithSummary("Add a registry").WithDescription("Tenant admins. Name, Kind (NuGet, Npm, PyPi, Oci, GitHubReleases, VsCodeMarketplace, OpenVsx), Url, SecretId of the key in the vault (or none), when the key ends, and the Packages each vessel publishes there: the name, the file pattern, and the commands where the defaults do not fit. Brokered lets Armada push itself, so no captain gets the key. The address holds no user name and no password. The package commands are stored commands." + SecretDestinationRule.Note + HostCommandRule.StoreNote).WithRequestBody(OpenApiJson.BodyFor<PackageRegistry>("The registry", true)).WithResponse(201, OpenApiJson.For<PackageRegistry>("The registry")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed, PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly")));

            app.Get("/api/v1/registries/{id}", req => authorized(req, async caller => await _Pipeline.Parts.Registries.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Registry not found")),
                api => api.WithTag(_Registries).WithSummary("Get a registry").WithDescription("A registry, its packages, and how its key stands: when it ends, whether the registry refused it the last time, the page where the registry issues a new one, and the releases it holds up.").WithParameter(Registry()).WithResponse(200, OpenApiJson.For<PackageRegistry>("The registry")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/registries/{id}", req => authorized(req, async caller => await _Pipeline.Parts.Registries.UpdateAsync(caller, RouteParameters.Get(req, "id"), Read<PackageRegistry>(req), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Registries).WithSummary("Update a registry").WithDescription("Tenant admins. Replaces the registry and its packages. Its kind never changes, and its address does not change while a release publishes there. A new value of the key is stored in the vault and keeps every grant; nothing changes here for it but when it ends. The package commands are stored commands." + SecretDestinationRule.Note + HostCommandRule.StoreNote).WithParameter(Registry()).WithRequestBody(OpenApiJson.BodyFor<PackageRegistry>("The registry", true)).WithResponse(200, OpenApiJson.For<PackageRegistry>("The registry")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed, PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly")).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A release publishes there now")));

            app.Delete("/api/v1/registries/{id}", req => authorized(req, async caller =>
                {
                    if (!await _Pipeline.Parts.Registries.DeleteAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)) throw new KeyNotFoundException("Registry not found");
                    req.Http.Response.StatusCode = 204;
                    return null;
                }),
                api => api.WithTag(_Registries).WithSummary("Remove a registry").WithDescription("Tenant admins. Removes it from Armada. What was published stays at the registry, and the publish intents stay as a record.").WithParameter(Registry()).WithResponse(204, OpenApiResponseMetadata.NoContent()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed, PersonOnly, ElevationRequired or AccountHeld")).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A release publishes there now")));

            app.Post("/api/v1/registries/{id}/probe", req => authorized(req, async caller =>
                {
                    RegistryProbeRequest body = Read<RegistryProbeRequest>(req, true);
                    return await _Pipeline.Parts.Registries.ProbeAsync(caller, RouteParameters.Get(req, "id"), body.Package, body.Version, req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag(_Registries).WithSummary("Ask a registry about a version").WithDescription("Asks the registry whether it holds a version of a package and with which digest. Without a package it asks about the first one, which shows whether the registry answers and takes the key. Absent means free only where a deleted version can be published again. Pushes nothing.").WithParameter(Registry()).WithRequestBody(OpenApiJson.BodyFor<RegistryProbeRequest>("Package and version", false)).WithResponse(200, OpenApiJson.For<RegistryProbeResult>("What the registry says")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/publish-intents", req => authorized(req, async caller => await IntentsAsync(caller, Query(req), req).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("List publish intents").WithDescription("Who holds which version of which package at which registry, newest first. status is a state: Intent, Pushed, Confirmed, Abandoned, Burned or Partial.").WithPaging().WithParameter(OfRelease()).WithResponse(200, OpenApiJson.For<EnumerationResult<PublishIntent>>("One page")));

            app.Post("/api/v1/publish-intents/enumerate", req => authorized(req, async caller => await IntentsAsync(caller, EnumerationRequestReader.Read(req, _Json), req).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Enumerate publish intents").WithDescription("The same list with paging and filters in the JSON body (EnumerationQuery).").WithParameter(OfRelease()).WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<PublishIntent>>("One page")));

            app.Get("/api/v1/publish-intents/{id}", req => authorized(req, async caller => await _Pipeline.ReadIntentAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Publish intent not found")),
                api => api.WithTag(_Releases).WithSummary("Get a publish intent").WithDescription("The claim of one release on one version, its state, the digest that was built, the digest the registry serves, and the parts of an image or a set of files.").WithParameter(Intent()).WithResponse(200, OpenApiJson.For<PublishIntent>("The intent")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/publish-intents/{id}/abandon", req => authorized(req, async caller => await _Pipeline.AbandonAsync(caller, RouteParameters.Get(req, "id"), Read<PublishIntentAbandonRequest>(req).Reason ?? "", req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Give up a publish intent").WithDescription("Frees a version that a stopped release claimed and never pushed. 409 after a push began: a version that may be at the registry is never free again.").WithParameter(Intent()).WithRequestBody(OpenApiJson.BodyFor<PublishIntentAbandonRequest>("Why", true)).WithResponse(200, OpenApiJson.For<PublishIntent>("The intent")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A push began, or the release still runs")));
        }

        private void RegisterReleases(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object?>>, Task<object?>> authorized)
        {
            app.Post("/api/v1/releases/preview", req => authorized(req, async caller => await _Pipeline.PreviewAsync(caller, Read<ReleaseStartRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Preview a release").WithDescription("Says what a release of a vessel would do, and starts nothing: the proposed version and why, the changes since the last release, the files that would change, the packages and where they would go, the commands, the secrets by name, the repositories that use them, and every condition that does not hold yet.").WithRequestBody(OpenApiJson.BodyFor<ReleaseStartRequest>("The vessel", true)).WithResponse(200, OpenApiJson.For<ReleasePreview>("What it would do")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/releases/start", req => authorized(req, async caller =>
                {
                    ReleaseRun run = await _Pipeline.StartAsync(caller, Read<ReleaseStartRequest>(req), req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return run;
                }),
                api => api.WithTag(_Releases).WithSummary("Start a release").WithDescription("A person's act. Runs the release pipeline for a vessel: Prepare, Approve version, Build and test, Verify, Publish, Confirm, Tag and notes, Propagate. A person approves the version before anything is built, and whoever verifies is not whoever publishes. DryRun builds and verifies and pushes nothing. A vessel has one release under way.").WithRequestBody(OpenApiJson.BodyFor<ReleaseStartRequest>("The vessel", true)).WithResponse(201, OpenApiJson.For<ReleaseRun>("The release")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("ReleaseBlocked with the condition, or a release is under way")));

            app.Get("/api/v1/releases/{id}/run", req => authorized(req, async caller => await _Pipeline.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release not found, or it was not started in the pipeline")),
                api => api.WithTag(_Releases).WithSummary("Get how a release stands").WithDescription("The stage and state of a release that runs in the pipeline, what it waits for, its version, commit and packages with their hashes, and the missions of its stages.").WithParameter(Release()).WithResponse(200, OpenApiJson.For<ReleaseRun>("The release")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/releases/{id}/version", req => authorized(req, async caller =>
                {
                    ReleaseVersionProposalRequest body = Read<ReleaseVersionProposalRequest>(req);
                    body.ReleaseId = RouteParameters.Get(req, "id");
                    return await _Pipeline.ProposeVersionAsync(caller, body, req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag(_Releases).WithSummary("Propose the version of a release").WithDescription("Proposes another number with a reason while the version waits for its approval. It approves nothing.").WithParameter(Release()).WithRequestBody(OpenApiJson.BodyFor<ReleaseVersionProposalRequest>("Version and reason", true)).WithResponse(200, OpenApiJson.For<ReleaseRun>("The release")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The version is decided")));

            app.Post("/api/v1/releases/{id}/retry", req => authorized(req, async caller => await _Pipeline.ResumeAsync(caller, RouteParameters.Get(req, "id"), Read<ReleaseResumeRequest>(req, true), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Retry a release").WithDescription("Goes on with a release that stopped, from the stage where it stopped; after a failed Verify it builds again. In Publish the registries are asked first and only what they do not hold is pushed. Accept says that a person looked and that the release may go on although a registry holds other content under a tag that can move, reports no digest, or the install check failed.").WithParameter(Release()).WithRequestBody(OpenApiJson.BodyFor<ReleaseResumeRequest>("Whether to accept what stopped it", false)).WithResponse(200, OpenApiJson.For<ReleaseRun>("The release")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("It did not stop")));

            app.Post("/api/v1/releases/{id}/cancel", req => authorized(req, async caller => await _Pipeline.CancelAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Cancel a release").WithDescription("Ends a release and frees the versions it never pushed. What is published stays: see withdraw. 409 while a push began and its registry has not answered.").WithParameter(Release()).WithResponse(200, OpenApiJson.For<ReleaseRun>("The release")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("It ended, or a push is not settled")));

            app.Post("/api/v1/releases/{id}/withdraw", req => authorized(req, async caller =>
                {
                    ReleaseApproval card = await _Pipeline.ProposeWithdrawalAsync(caller, RouteParameters.Get(req, "id"), Read<ReleaseWithdrawRequest>(req), req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return card;
                }),
                api => api.WithTag(_Releases).WithSummary("Propose to withdraw a release").WithDescription("Opens a release approval with the reason. Only after a person approves it does Armada withdraw the version the way each registry does: unlist, deprecate, yank, or delete the tag. Copies that were installed stay. The number is never used again.").WithParameter(Release()).WithRequestBody(OpenApiJson.BodyFor<ReleaseWithdrawRequest>("Why", true)).WithResponse(201, OpenApiJson.For<ReleaseApproval>("The question")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Nothing is published, or the release still runs")));
        }

        private void RegisterApprovals(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object?>>, Task<object?>> authorized)
        {
            app.Get("/api/v1/release-approvals", req => authorized(req, async caller => await ApprovalsAsync(caller, Query(req), req).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("List release approvals").WithDescription("The questions for a person: which version a release gets, whether a release is withdrawn, and whether a push that nobody can confirm is lost. Newest first. An administrator sees the tenant's, others those they were asked. status is a state: Open, Approved, Rejected, Stale or Closed.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<ReleaseApproval>>("One page")));

            app.Post("/api/v1/release-approvals/enumerate", req => authorized(req, async caller => await ApprovalsAsync(caller, EnumerationRequestReader.Read(req, _Json), req).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Enumerate release approvals").WithDescription("The same list with paging and filters in the JSON body (EnumerationQuery).").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<ReleaseApproval>>("One page")));

            app.Get("/api/v1/release-approvals/{id}", req => authorized(req, async caller => await _Pipeline.Parts.Approvals.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release approval not found")),
                api => api.WithTag(_Releases).WithSummary("Get a release approval").WithDescription("The current and the proposed version with the reason, the other numbers and when each fits, the changes, the files and packages, and what cannot be undone. A card that went stale names the one that replaced it through its release.").WithParameter(Approval()).WithResponse(200, OpenApiJson.For<ReleaseApproval>("The question")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/release-approvals/{id}/approve", req => authorized(req, async caller => await AnswerAsync(caller, req, true).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Approve a release").WithDescription("A person's act from an elevated session: no token and no employee approves a version or a withdrawal, or declares a push lost. A lost push needs a comment that says why, and ends the release as failed; the version counts as possibly published. Version takes another number than the proposed one. 409 Stale when more landed since the question was asked: Armada asks again, and nothing is approved.").WithParameter(Approval()).WithRequestBody(OpenApiJson.BodyFor<ReleaseAnswerRequest>("Version and comment", false)).WithResponse(200, OpenApiJson.For<ReleaseApproval>("The answered question")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Stale, or answered already")));

            app.Post("/api/v1/release-approvals/{id}/reject", req => authorized(req, async caller => await AnswerAsync(caller, req, false).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Reject a release").WithDescription("Says no in the person's own session. The release of a rejected version ends and nothing was published; a rejected withdrawal changes nothing.").WithParameter(Approval()).WithRequestBody(OpenApiJson.BodyFor<ReleaseAnswerRequest>("Comment", false)).WithResponse(200, OpenApiJson.For<ReleaseApproval>("The answered question")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Answered already")));
        }

        private void RegisterVersions(Webserver app, Func<ApiRequest, Func<AuthContext, Task<object?>>, Task<object?>> authorized)
        {
            app.Get("/api/v1/vessels/{id}/release-settings", req => authorized(req, async caller => await _Pipeline.ReadSettingsAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Get how a vessel is released").WithDescription("The files that hold the version with the pattern for each, the tag pattern, the changelog, the smoke command, and whether a version change outside a release is stopped. Locations that nobody set are detected.").WithParameter(Vessel()).WithResponse(200, OpenApiJson.For<VesselReleaseSettings>("The settings")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/vessels/{id}/release-settings", req => authorized(req, async caller => await _Pipeline.SaveSettingsAsync(caller, RouteParameters.Get(req, "id"), Read<VesselReleaseSettings>(req), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("Update how a vessel is released").WithDescription("Tenant admins, as a person. Each location is a file inside the repository and a regular expression with a group around the version. The tag pattern names {version} once.").WithParameter(Vessel()).WithRequestBody(OpenApiJson.BodyFor<VesselReleaseSettings>("The settings", true)).WithResponse(200, OpenApiJson.For<VesselReleaseSettings>("The settings")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/objectives/{id}/versions", req => authorized(req, async caller => await _Pipeline.EnumerateObjectiveVersionsAsync(await ObjectiveAsync(caller, req).ConfigureAwait(false), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Releases).WithSummary("List the versions an objective may write").WithDescription("The version numbers a person approved for the work of an objective. Any other change of a version outside a release stops its mission.").WithParameter(Objective()).WithResponse(200, OpenApiJson.For<List<ObjectiveVersionApproval>>("The versions")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/objectives/{id}/versions", req => authorized(req, async caller =>
                {
                    ObjectiveVersionApproval approval = await _Pipeline.ApproveObjectiveVersionAsync(caller, await ObjectiveAsync(caller, req).ConfigureAwait(false), Read<ObjectiveVersionRequest>(req).Version, req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return approval;
                }),
                api => api.WithTag(_Releases).WithSummary("Let an objective write a version").WithDescription("A person's act from an elevated session. The missions of the objective may then change the version of their repository to exactly this number.").WithParameter(Objective()).WithRequestBody(OpenApiJson.BodyFor<ObjectiveVersionRequest>("The version", true)).WithResponse(201, OpenApiJson.For<ObjectiveVersionApproval>("The approval")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/objectives/{id}/versions/{version}", req => authorized(req, async caller =>
                {
                    if (!await _Pipeline.RevokeObjectiveVersionAsync(caller, await ObjectiveAsync(caller, req).ConfigureAwait(false), RouteParameters.Get(req, "version"), req.Http.Token).ConfigureAwait(false)) throw new KeyNotFoundException("That version was not approved for this objective");
                    req.Http.Response.StatusCode = 204;
                    return null;
                }),
                api => api.WithTag(_Releases).WithSummary("Take back a version of an objective").WithDescription("The missions of the objective may no longer write this version. What landed stays.").WithParameter(Objective()).WithParameter(OpenApiParameterMetadata.Path("version", "The version")).WithResponse(204, OpenApiResponseMetadata.NoContent()).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private async Task<object> AnswerAsync(AuthContext caller, ApiRequest req, bool approve)
        {
            ReleaseAnswerRequest body = Read<ReleaseAnswerRequest>(req, true);
            body.Approve = approve;
            return await _Pipeline.AnswerAsync(caller, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
        }

        private async Task<object> IntentsAsync(AuthContext caller, EnumerationQuery query, ApiRequest req)
        {
            return await _Pipeline.EnumerateIntentsAsync(caller, query, State<PublishIntentStateEnum>(query.Status), QueryValueReader.Read(req.Query, "releaseId"), req.Http.Token).ConfigureAwait(false);
        }

        private async Task<object> ApprovalsAsync(AuthContext caller, EnumerationQuery query, ApiRequest req)
        {
            return await _Pipeline.Parts.Approvals.EnumerateAsync(caller, query, State<ReleaseApprovalStateEnum>(query.Status), req.Http.Token).ConfigureAwait(false);
        }

        private async Task<Objective> ObjectiveAsync(AuthContext caller, ApiRequest req)
        {
            return await _Objectives.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Objective not found");
        }

        private static T? State<T>(string? text) where T : struct, Enum
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            return Armada.Core.EnumNames.TryParse(text.Trim(), true, out T state) ? state : throw new ArgumentException("status is one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }

        private static OpenApiParameterMetadata Registry()
        {
            return OpenApiParameterMetadata.Path("id", "Registry ID (" + Armada.Core.Constants.RegistryIdPrefix + " prefix)");
        }

        private static OpenApiParameterMetadata Intent()
        {
            return OpenApiParameterMetadata.Path("id", "Publish intent ID (" + Armada.Core.Constants.PublishIntentIdPrefix + " prefix)");
        }

        private static OpenApiParameterMetadata Approval()
        {
            return OpenApiParameterMetadata.Path("id", "Release approval ID (" + Armada.Core.Constants.ReleaseApprovalIdPrefix + " prefix)");
        }

        private static OpenApiParameterMetadata Release()
        {
            return OpenApiParameterMetadata.Path("id", "Release ID (rel_ prefix)");
        }

        private static OpenApiParameterMetadata Vessel()
        {
            return OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)");
        }

        private static OpenApiParameterMetadata Objective()
        {
            return OpenApiParameterMetadata.Path("id", "Objective ID (obj_ prefix)");
        }

        private static OpenApiParameterMetadata OfRelease()
        {
            return OpenApiParameterMetadata.Query("releaseId", "Only those of one release (rel_ prefix)", false);
        }

        private static EnumerationQuery Query(ApiRequest req)
        {
            EnumerationQuery query = new EnumerationQuery();
            query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
            return query;
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private T Read<T>(ApiRequest req, bool optional = false) where T : class, new()
        {
            string body = req.Http.Request.DataAsString ?? "";
            if (String.IsNullOrWhiteSpace(body)) return optional ? new T() : throw new ArgumentException("A JSON body (" + typeof(T).Name + ") is required");
            try
            {
                return JsonSerializer.Deserialize<T>(body, _Json) ?? throw new ArgumentException("A JSON body (" + typeof(T).Name + ") is required");
            }
            catch (JsonException ex)
            {
                throw new ArgumentException("The JSON body is not valid: " + ex.Message, ex);
            }
        }

        #endregion
    }
}
