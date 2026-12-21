namespace Armada.Server.Routes
{
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Text.Json;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Server;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;

    /// <summary>
    /// REST API routes for vessel management.
    /// </summary>
    public class VesselRoutes
    {
        /// <summary>
        /// Black box capture for the missions a vessel deletion cancels (step VesselDeleted), or null.
        /// </summary>
        public Armada.Core.BlackBox.IBlackBoxCapture? BlackBox { get; set; } = null;

        private readonly DatabaseDriver _database;
        private readonly VesselReadinessService _readiness;
        private readonly LandingPreviewService _landingPreview;
        private readonly Func<string, string, string?, string?, string?, string?, string?, string?, Task> _emitEvent;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly IDockService? _dockService;
        private readonly VesselContextService? _contextService;
        private readonly IGitService? _git;
        private readonly ArmadaSettings? _settings;
        private readonly IVesselService _VesselService;
        private readonly ManualLandingReconciler? _ManualLandingReconciler;

        /// <summary>
        /// Looks in commits for the values of secrets before a branch is pushed or merged.
        /// </summary>
        public CommitSecretCheck CommitSecrets { get; set; }
        private readonly VesselHostResolver? _Hosts;
        private readonly IAdmiralService? _Admiral;
        private readonly VesselGitStatusCache _GitStatusCache = new VesselGitStatusCache();

        /// <summary>
        /// Black box lifecycle hooks (retention cascades and expiry recomputes after deletes and updates), or null.
        /// </summary>
        public Armada.Core.BlackBox.IBlackBoxLifecycleHooks? BlackBoxHooks { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="readiness">Readiness evaluation service.</param>
        /// <param name="landingPreview">Landing-preview evaluation service.</param>
        /// <param name="emitEvent">Event broadcast callback.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        /// <param name="dockService">Optional dock service for worktree cleanup during vessel deletion.</param>
        /// <param name="contextService">Optional service that builds/refines a vessel's Model Context.</param>
        /// <param name="git">Optional git service for branch management operations.</param>
        /// <param name="settings">Optional application settings for repository path resolution.</param>
        /// <param name="vesselService">Optional shared vessel creation service. Defaults to a new <see cref="VesselService"/>.</param>
        /// <param name="manualLandingReconciler">Optional reconciler that completes manual-landing missions after a branch merge.</param>
        /// <param name="hosts">Optional resolver that finds a vessel's checkout on a connected Harbor when the Admiral has no
        /// repository for it (git status and the branch, history, push, and merge routes then run on that Harbor).</param>
        /// <param name="admiral">Optional admiral service; deleting a vessel cancels its active missions through it, which stops
        /// their agent processes. Without it the missions are only marked cancelled.</param>
        public VesselRoutes(
            DatabaseDriver database,
            VesselReadinessService readiness,
            LandingPreviewService landingPreview,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEvent,
            JsonSerializerOptions jsonOptions,
            IDockService? dockService = null,
            VesselContextService? contextService = null,
            IGitService? git = null,
            ArmadaSettings? settings = null,
            IVesselService? vesselService = null,
            ManualLandingReconciler? manualLandingReconciler = null,
            VesselHostResolver? hosts = null,
            IAdmiralService? admiral = null)
        {
            _Admiral = admiral;
            _ManualLandingReconciler = manualLandingReconciler;
            _Hosts = hosts;
            _database = database;
            CommitSecrets = new CommitSecretCheck(_database, new SyslogLogging.LoggingModule(), null, null);
            _readiness = readiness ?? throw new ArgumentNullException(nameof(readiness));
            _landingPreview = landingPreview ?? throw new ArgumentNullException(nameof(landingPreview));
            _emitEvent = emitEvent;
            _jsonOptions = jsonOptions;
            _dockService = dockService;
            _contextService = contextService;
            _git = git;
            _settings = settings;
            _VesselService = vesselService ?? new VesselService(database);
        }

        private bool Hosted => _settings != null && _settings.HostedMode;

        // The repository URL rules (always) and, on a hosted Admiral, no LocalPath or WorkingDirectory from anyone but a
        // global admin (HostedModePolicy). Throws ArgumentException.
        private void EnsureVesselInputAllowed(AuthContext ctx, Vessel incoming, Vessel? existing)
        {
            if (_settings != null) new HostedModePolicy(_settings).EnsureVesselInputAllowed(ctx, incoming, existing);
            else if (existing == null || !String.Equals(existing.RepoUrl, incoming.RepoUrl, StringComparison.Ordinal)) RepoUrlValidator.Validate(incoming.RepoUrl, false);
        }

        /// <summary>
        /// Resolve the bare repository path for a vessel, where all mission branches live.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <returns>The bare repository path, or null when it cannot be resolved or does not exist.</returns>
        private string? ResolveRepoPath(Vessel vessel)
        {
            // A hosted Admiral (2.0.0) never uses a repository on its own host; branch routes go to a Harbor checkout.
            if (Hosted) return null;
            if (!String.IsNullOrEmpty(vessel.LocalPath) && Directory.Exists(vessel.LocalPath)) return vessel.LocalPath;
            // A local-clone vessel (e.g. one created from a file:// URL, as the Armada self-rebuild vessel is)
            // carries only a WorkingDirectory -- the operator's own clone. Fall back to it so git operations
            // such as branch listing work, which is what populates the Rebuild page's branch picker.
            if (!String.IsNullOrEmpty(vessel.WorkingDirectory) && Directory.Exists(vessel.WorkingDirectory)) return vessel.WorkingDirectory;
            if (_settings != null && !String.IsNullOrEmpty(vessel.Name))
            {
                string candidate = Path.Combine(_settings.ReposDirectory, vessel.Name + ".git");
                if (Directory.Exists(candidate)) return candidate;
            }

            return null;
        }

        /// <summary>
        /// The repository a branch route works in: the Admiral-side repository (<see cref="ResolveRepoPath"/>) when there is
        /// one, otherwise the vessel's checkout on a connected Harbor that can serve it, through that Harbor's git.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="userId">The calling user (Harbor scoping), or null.</param>
        /// <returns>The target; <see cref="VesselRepositoryTarget.Error"/> says why when there is none.</returns>
        private async Task<VesselRepositoryTarget> ResolveRepositoryAsync(Vessel vessel, string? userId)
        {
            string? local = ResolveRepoPath(vessel);
            if (local != null && _git != null) return new VesselRepositoryTarget(_git, local, null);

            if (_Hosts != null)
            {
                VesselHostResolution resolution = await _Hosts.TryResolveAsync(vessel, userId).ConfigureAwait(false);
                if (resolution.Host != null) return new VesselRepositoryTarget(resolution.Host.Git, resolution.Host.WorkingDirectory, null, resolution.Host.HarborId);
                return new VesselRepositoryTarget(null, null, "No repository found for this vessel: " + resolution.Message);
            }

            return new VesselRepositoryTarget(null, null, "No repository found for this vessel");
        }

        // Why a branch may not go into another one or to the remote: one of its commits holds the value of a secret that a run on the
        // vessel was given. Commits at alsoThere count as gone already. Null when it may.
        private async Task<string?> SecretRefusalAsync(Vessel vessel, string? userId, VesselRepositoryTarget repo, string branch, string target, string? alsoThere)
        {
            CommitSecretWork work = new CommitSecretWork { TenantId = vessel.TenantId ?? Constants.DefaultTenantId, UserId = userId, VesselId = vessel.Id, EntityType = "vessel", EntityId = vessel.Id };
            string? there = alsoThere == null ? null : await repo.Git!.ResolveBranchTipAsync(repo.Path!, alsoThere).ConfigureAwait(false);
            return (await CommitSecrets.FindAsync(work, repo.Git!, repo.HarborId, repo.Path!, branch, target, new[] { there }).ConfigureAwait(false))?.ToMessage().Text;
        }

        // A merge looks at the commits the source brings. When the target is pushed, it also looks at the commits of the target that
        // the remote has on neither the default branch nor the target, also when the target was never pushed.
        private async Task<string?> MergeSecretRefusalAsync(Vessel vessel, string? userId, VesselRepositoryTarget repo, string source, string target, bool push)
        {
            string? held = await SecretRefusalAsync(vessel, userId, repo, source, target, push ? null : target).ConfigureAwait(false);
            if (held != null || !push) return held;
            return await SecretRefusalAsync(vessel, userId, repo, target, vessel.DefaultBranch, "refs/remotes/origin/" + target).ConfigureAwait(false);
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication middleware.</param>
        /// <param name="authz">Authorization service.</param>
        public void Register(
            Webserver app,
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            // Vessels
            app.Get("/api/v1/vessels", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                Stopwatch sw = Stopwatch.StartNew();
                EnumerationResult<Vessel> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Vessels.EnumerateAsync(q), (t, q) => _database.Vessels.EnumerateAsync(t, q), (t, u, q) => _database.Vessels.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("List all vessels")
                .WithDescription("Returns all registered vessels (git repositories), optionally filtered by fleet.")
                .WithParameter(OpenApiParameterMetadata.Query("fleetId", "Filter by fleet ID", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Vessel>>("Paginated vessel list")));

            app.Post<EnumerationQuery>("/api/v1/vessels/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = JsonSerializer.Deserialize<EnumerationQuery>(req.Http.Request.DataAsString, _jsonOptions) ?? new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                Stopwatch sw = Stopwatch.StartNew();
                EnumerationResult<Vessel> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Vessels.EnumerateAsync(q), (t, q) => _database.Vessels.EnumerateAsync(t, q), (t, u, q) => _database.Vessels.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Enumerate vessels")
                .WithDescription("Paginated enumeration of vessels with optional filtering and sorting.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Enumeration query", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Vessel>>("One page")));

            app.Post<Vessel>("/api/v1/vessels", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                RemovedRequestNames.EnsureNoAutoApprove(req.Http.Request.DataAsString, "Vessel.AutoApprove");
                Vessel vessel = JsonSerializer.Deserialize<Vessel>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Vessel.");
                using (JsonDocument body = JsonDocument.Parse(req.Http.Request.DataAsString))
                {
                    if (!body.RootElement.EnumerateObject().Any(p => String.Equals(p.Name, "maxParallelVoyages", StringComparison.OrdinalIgnoreCase)))
                        vessel.MaxParallelVoyages = _settings?.Concurrency.DefaultVesselMaxParallelVoyages ?? Constants.DefaultVesselMaxParallelVoyages;
                    if (!body.RootElement.EnumerateObject().Any(p => String.Equals(p.Name, "maxParallelMissionsPerVoyage", StringComparison.OrdinalIgnoreCase)))
                        vessel.MaxParallelMissionsPerVoyage = _settings?.Concurrency.DefaultVesselMaxParallelMissionsPerVoyage ?? Constants.DefaultVesselMaxParallelMissionsPerVoyage;
                }
                if (String.IsNullOrEmpty(vessel.RepoUrl))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "repoUrl is required when creating a vessel" };
                }
                try
                {
                    vessel.WorkerEnvelope = WorkerEnvelopeRules.Normalize(vessel.WorkerEnvelope);
                }
                catch (ArgumentException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(ex) };
                }
                vessel.TenantId = ctx.TenantId;
                vessel.UserId = ctx.UserId;
                try
                {
                    EnsureVesselInputAllowed(ctx, vessel, null);
                }
                catch (ArgumentException ex)
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
                await HostCommandRule.RequireStoreAsync(_database, ctx, null, StoredCommands.Of(vessel), HostCommandRule.MayRunOnAdmiralHost(Hosted, vessel)).ConfigureAwait(false);
                vessel = await _VesselService.CreateAsync(vessel, false).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return vessel;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Create a vessel")
                .WithDescription("Registers a new vessel (git repository) and returns it with an assigned ID. Its Definition of Done build and test commands and its Test, Lint and Audit commands are stored commands." + HostCommandRule.StoreNote)
                .WithRequestBody(OpenApiJson.BodyFor<Vessel>("Vessel data", true))
                .WithResponse(201, OpenApiJson.For<Vessel>("Created vessel"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A vessel with that name already exists (Data: DuplicateEntityErrorDetail)")));

            app.Get("/api/v1/vessels/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                return (object)vessel;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Get a vessel")
                .WithDescription("Returns a single vessel by ID.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithResponse(200, OpenApiJson.For<Vessel>("Vessel details"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put<LandingModeChangeRequest>("/api/v1/vessels/{id}/landing-mode", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? existing = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                LandingModeChangeRequest? change;
                try { change = JsonSerializer.Deserialize<LandingModeChangeRequest>(req.Http.Request.DataAsString, _jsonOptions); }
                catch (JsonException)
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Supply LandingMode as None, LocalMerge, MergeAndPush, PullRequest, MergeQueue, or null to inherit." }; }
                if (change == null || change.LandingMode.HasValue && !Enum.IsDefined(change.LandingMode.Value))
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Unknown landing mode." }; }
                if (change.LandingMode == LandingModeEnum.LocalMerge)
                {
                    if (String.IsNullOrWhiteSpace(existing.WorkingDirectory) || String.IsNullOrWhiteSpace(existing.LocalPath))
                    { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Local Merge needs a working directory and local path." }; }
                }
                existing.LandingMode = change.LandingMode;
                // Configuration only: no mission transition, landing dispatch, or release of a landing hold.
                await _database.Vessels.UpdateAsync(existing).ConfigureAwait(false);
                await _emitEvent("vessel.landing_mode_changed", "Landing mode changed to " + (change.LandingMode?.ToString() ?? "Inherited"),
                    null, null, existing.Id, null, existing.TenantId, existing.UserId).ConfigureAwait(false);
                return (object)change;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Set vessel landing mode")
                .WithDescription("Changes only the vessel landing mode. LandingMode is required; null inherits. Does not land finished work or release held landings. Use the existing mission Land action afterwards. LocalMerge requires a working directory and local path on the affected vessels.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID"))
                .WithRequestBody(OpenApiJson.BodyFor<LandingModeChangeRequest>("Landing mode override, or null to inherit", true))
                .WithResponse(200, OpenApiJson.For<LandingModeChangeRequest>("Saved landing mode"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put<Vessel>("/api/v1/vessels/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? existing = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                string? missingFields = VesselReplacementFields.MissingFieldsMessage(
                    JsonSerializer.Deserialize<VesselReplacementFields>(req.Http.Request.DataAsString, _jsonOptions), "PUT /api/v1/vessels/{id}");
                if (missingFields != null)
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = missingFields }; }
                RemovedRequestNames.EnsureNoAutoApprove(req.Http.Request.DataAsString, "Vessel.AutoApprove");
                Vessel updated = JsonSerializer.Deserialize<Vessel>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Vessel.");
                updated = EntityUpdateMerger.MergeVessel(existing, updated);
                try
                {
                    EnsureVesselInputAllowed(ctx, updated, existing);
                    updated.WorkerEnvelope = WorkerEnvelopeRules.Normalize(updated.WorkerEnvelope);
                }
                catch (ArgumentException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(ex) };
                }
                await HostCommandRule.RequireStoreAsync(_database, ctx, StoredCommands.Of(existing), StoredCommands.Of(updated), HostCommandRule.MayRunOnAdmiralHost(Hosted, updated)).ConfigureAwait(false);
                await DuplicateEntityGuard.EnsureVesselNameAvailableAsync(_database, updated).ConfigureAwait(false);
                updated = await _database.Vessels.UpdateAsync(updated).ConfigureAwait(false);
                if (BlackBoxHooks != null && existing.BlackBoxRetentionDays != updated.BlackBoxRetentionDays) await BlackBoxHooks.OnVesselUpdatedAsync(updated.Id).ConfigureAwait(false);
                return (object)updated;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Update a vessel")
                .WithDescription("Updates an existing vessel by ID. Its Definition of Done build and test commands and its Test, Lint and Audit commands are stored commands." + HostCommandRule.StoreNote)
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly"))
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<Vessel>("Updated vessel data", true))
                .WithResponse(200, OpenApiJson.For<Vessel>("Updated vessel"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A vessel with that name already exists (Data: DuplicateEntityErrorDetail)")));

            app.Patch<Vessel>("/api/v1/vessels/{id}/context", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? existing = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                RemovedRequestNames.EnsureNoAutoApprove(req.Http.Request.DataAsString, "Vessel.AutoApprove");
                Vessel patch = JsonSerializer.Deserialize<Vessel>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Vessel.");
                if (patch.ProjectContext != null)
                    existing.ProjectContext = patch.ProjectContext;
                if (patch.StyleGuide != null)
                    existing.StyleGuide = patch.StyleGuide;
                if (patch.ModelContext != null)
                    existing.ModelContext = patch.ModelContext;
                existing = await _database.Vessels.UpdateAsync(existing).ConfigureAwait(false);
                return (object)existing;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Update vessel context")
                .WithDescription("Updates only the ProjectContext and StyleGuide fields of a vessel.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<Vessel>("Vessel context data (projectContext, styleGuide)", true))
                .WithResponse(200, OpenApiJson.For<Vessel>("Updated vessel"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/vessels/{id}/git-status", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }

                // Reused for a couple of minutes: each read fetches from the remote and runs git three times, on a
                // Harbor as processes on the developer's machine, and list screens ask for every vessel on each refresh.
                return (object)await _GitStatusCache.GetAsync(id + "\n" + (ctx.UserId ?? ""), () => ReadGitStatusAsync(vessel, ctx.UserId)).ConfigureAwait(false);
            },
            api => api
                .WithResponse(200, OpenApiJson.For<VesselGitStatusResponse>("Commits ahead of and behind the remote"))
                .WithTag("Vessels")
                .WithSummary("Get vessel git status")
                .WithDescription("Returns commits ahead/behind the remote default branch for the vessel's working directory. The result (which fetches from the remote) is reused for up to two minutes, or 15 seconds when it is an error.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/vessels/{id}/branches/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                if (_git == null) { req.Http.Response.StatusCode = 503; return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Git service is not available"); }
                EnumerationQuery query;
                try
                {
                    query = EnumerationRequestReader.Read(req, _jsonOptions);
                }
                catch (JsonException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Request body is not valid: " + ex.Message };
                }

                string defaultBranch = vessel.DefaultBranch ?? "main";
                VesselRepositoryTarget repo = await ResolveRepositoryAsync(vessel, ctx.UserId).ConfigureAwait(false);
                // git for-each-ref has no offset, so the ref list (one line per branch, no per-branch work) is read whole and
                // the page is cut from it with an exact total; the per-branch divergence below runs only for the page.
                List<BranchInfo> all = new List<BranchInfo>();
                string? error = repo.Found ? null : repo.Error;
                if (repo.Found)
                {
                    try { all = new List<BranchInfo>(await repo.Git!.ListBranchTipsAsync(repo.Path!, defaultBranch).ConfigureAwait(false)); }
                    catch (Exception ex) { error = "Git error: " + ex.Message; }
                }

                query.BindTo(id);
                EnumerationResult<BranchInfo> page = EnumerationResult<BranchInfo>.Page(query, all);
                // Divergence costs one git command per branch, so it is measured only for the branches on this page.
                if (repo.Found && error == null && page.Objects.Count > 0)
                {
                    try { await repo.Git!.MeasureBranchDivergenceAsync(repo.Path!, defaultBranch, page.Objects).ConfigureAwait(false); }
                    catch (Exception ex) { error = "Git error: " + ex.Message; }
                }
                BranchEnumerationResult branches = new BranchEnumerationResult { VesselId = id, DefaultBranch = defaultBranch, Error = error };
                branches.TakePage(page);
                return branches;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Enumerate vessel branches")
                .WithDescription("One page of a vessel's branches (in git order, the default branch first), with its default branch and a git error when they could not be read. Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken). The ref list is read with one git command and cut to the page; ahead/behind is measured only for the branches on the page. A malformed body is 400.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and filters", false))
                .WithResponse(200, OpenApiJson.For<BranchEnumerationResult>("One page")));

            app.Get("/api/v1/vessels/{id}/history/activity", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                if (_git == null) { req.Http.Response.StatusCode = 503; return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Git service is not available"); }

                string branch = NormalizeEmpty(QueryValueReader.Read(req.Query, "branch")) ?? DefaultBranchOf(vessel);
                if (!GitRevisionNames.IsSafeBranchName(branch)) { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "branch is not a valid branch name" }; }

                int offset = 0;
                string? offsetRaw = NormalizeEmpty(QueryValueReader.Read(req.Query, "utcOffsetMinutes"));
                if (offsetRaw != null && !Int32.TryParse(offsetRaw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out offset))
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "utcOffsetMinutes must be an integer" }; }
                if (Math.Abs(offset) > Constants.VesselHistoryMaxUtcOffsetMinutes)
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "utcOffsetMinutes must be between -" + Constants.VesselHistoryMaxUtcOffsetMinutes + " and " + Constants.VesselHistoryMaxUtcOffsetMinutes }; }

                string? fromRaw = NormalizeEmpty(QueryValueReader.Read(req.Query, "from"));
                string? toRaw = NormalizeEmpty(QueryValueReader.Read(req.Query, "to"));
                DateTime to = DateTime.UtcNow.AddMinutes(offset).Date;
                if (toRaw != null && !TryParseDay(toRaw, out to))
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "to must be a date in yyyy-MM-dd form" }; }
                DateTime from = to.AddDays(-364);
                if (fromRaw != null && !TryParseDay(fromRaw, out from))
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "from must be a date in yyyy-MM-dd form" }; }
                if (from > to)
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "from must not be after to" }; }
                if ((to - from).TotalDays > Constants.VesselHistoryMaxActivityRangeDays)
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "The range from..to must be at most " + Constants.VesselHistoryMaxActivityRangeDays + " days" }; }

                VesselRepositoryTarget repo = await ResolveRepositoryAsync(vessel, ctx.UserId).ConfigureAwait(false);
                if (!repo.Found)
                    return EmptyActivity(id, branch, from, to, offset, repo.Error ?? "No repository found for this vessel");

                try
                {
                    VesselCommitActivity activity = await repo.Git!.GetCommitActivityAsync(repo.Path!, branch, from, to, offset).ConfigureAwait(false);
                    activity.VesselId = id;
                    return activity;
                }
                catch (Exception ex)
                {
                    return EmptyActivity(id, branch, from, to, offset, "Git error: " + ex.Message);
                }
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Get vessel commit activity")
                .WithDescription("Returns per-day commit counts on a vessel branch for the history heatmap: one zero-filled entry per day from 'from' to 'to' inclusive, bucketed by committer date shifted by utcOffsetMinutes, plus the range total, the largest day count, and the committer dates of the first and last commits on the branch. Repository problems (no local clone yet, unknown branch, git failure) return 200 with Error set.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("branch", "Branch to read (default: the vessel's default branch, else main)", false))
                .WithParameter(OpenApiParameterMetadata.Query("from", "First day, yyyy-MM-dd (default: 364 days before 'to')", false))
                .WithParameter(OpenApiParameterMetadata.Query("to", "Last day, yyyy-MM-dd, inclusive (default: today in the offset); at most 1830 days after 'from'", false))
                .WithParameter(OpenApiParameterMetadata.Query("utcOffsetMinutes", "UTC offset in minutes to bucket days in, -840 to 840 (default 0)", false, OpenApiSchemaMetadata.Integer()))
                .WithResponse(200, OpenApiJson.For<VesselCommitActivity>("Per-day commit counts (Error set for repository problems)"))
                .WithResponse(400, OpenApiJson.For<ApiErrorResponse>("Invalid branch, dates, range, or offset (Error BadRequest)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("Git service is not available (Error ServiceUnavailable)")));

            app.Get("/api/v1/vessels/{id}/history/commits", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                if (_git == null) { req.Http.Response.StatusCode = 503; return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Git service is not available"); }

                int limit = Constants.VesselHistoryDefaultPageSize;
                string? limitRaw = NormalizeEmpty(QueryValueReader.Read(req.Query, "limit"));
                if (limitRaw != null && !Int32.TryParse(limitRaw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out limit))
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "limit must be an integer" }; }
                if (limit < 1 || limit > Constants.VesselHistoryMaxPageSize)
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "limit must be between 1 and " + Constants.VesselHistoryMaxPageSize }; }

                VesselCommitCursor? cursor = null;
                string? cursorRaw = NormalizeEmpty(QueryValueReader.Read(req.Query, "cursor"));
                string branch;
                long? until = null;
                if (cursorRaw != null)
                {
                    if (!VesselCommitCursor.TryDecode(cursorRaw, out cursor) || cursor == null)
                    { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "cursor is not valid; pass a NextCursor value unchanged" }; }
                    branch = cursor.Branch;
                    until = cursor.Until;
                }
                else
                {
                    branch = NormalizeEmpty(QueryValueReader.Read(req.Query, "branch")) ?? DefaultBranchOf(vessel);
                    if (!GitRevisionNames.IsSafeBranchName(branch)) { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "branch is not a valid branch name" }; }
                    string? beforeRaw = NormalizeEmpty(QueryValueReader.Read(req.Query, "before"));
                    if (beforeRaw != null)
                    {
                        if (!TryParseBefore(beforeRaw, out long beforeUntil))
                        { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "before must be an ISO 8601 date or date-time (yyyy-MM-dd means the start of that day in UTC)" }; }
                        until = beforeUntil;
                    }
                }

                VesselCommitPage page = new VesselCommitPage { VesselId = id, Branch = branch };
                VesselRepositoryTarget repo = await ResolveRepositoryAsync(vessel, ctx.UserId).ConfigureAwait(false);
                if (!repo.Found)
                {
                    page.Error = repo.Error;
                    return page;
                }

                try
                {
                    string? tip = cursor != null ? cursor.Tip : await repo.Git!.ResolveBranchTipAsync(repo.Path!, branch).ConfigureAwait(false);
                    if (tip == null)
                    {
                        page.Error = "Branch " + branch + " was not found or has no commits";
                        return page;
                    }

                    int skip = cursor != null ? cursor.Skip : 0;
                    GitCommitLogPage log = await repo.Git!.GetCommitLogAsync(repo.Path!, tip, until, skip, limit).ConfigureAwait(false);
                    page.Commits = log.Commits;
                    if (log.HasMore)
                    {
                        VesselCommitCursor next = new VesselCommitCursor { Branch = branch, Tip = tip, Until = until, Skip = skip + log.Commits.Count };
                        page.NextCursor = next.Encode();
                    }
                    return page;
                }
                catch (Exception ex)
                {
                    page.Error = "Git error: " + ex.Message;
                    return page;
                }
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("List vessel commits")
                .WithDescription("Returns one page of a vessel branch's commit history, newest commit date first (git log --date-order), each commit with its author, committer, dates, message, and changed files with added and deleted lines (merge commits against their first parent; at most 200 files listed per commit, FilesTruncated set beyond that). Follow NextCursor for older pages: the cursor pins the branch tip the first page resolved, so commits that land later do not shift paging; pass it alone (branch and before are then ignored). NextCursor is null on the last page. Repository problems return 200 with Error set.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("branch", "Branch to read (default: the vessel's default branch, else main); ignored with cursor", false))
                .WithParameter(OpenApiParameterMetadata.Query("before", "Only commits with a commit date strictly before this instant (ISO 8601; a bare yyyy-MM-dd means the start of that day in UTC); ignored with cursor", false))
                .WithParameter(OpenApiParameterMetadata.Query("cursor", "Opaque cursor from the previous page's NextCursor", false))
                .WithParameter(OpenApiParameterMetadata.Query("limit", "Page size, 1-200 (default 50)", false, OpenApiSchemaMetadata.Integer()))
                .WithResponse(200, OpenApiJson.For<VesselCommitPage>("One page of commits (Error set for repository problems)"))
                .WithResponse(400, OpenApiJson.For<ApiErrorResponse>("Invalid branch, before, cursor, or limit (Error BadRequest)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("Git service is not available (Error ServiceUnavailable)")));

            app.Post<BranchActionRequest>("/api/v1/vessels/{id}/branches/push", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                if (_git == null) { req.Http.Response.StatusCode = 503; return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Git service is not available"); }
                BranchActionRequest pushBody = JsonSerializer.Deserialize<BranchActionRequest>(req.Http.Request.DataAsString, _jsonOptions) ?? new BranchActionRequest();
                if (String.IsNullOrWhiteSpace(pushBody.Branch)) { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Branch is required" }; }

                // Pushing a protected branch itself publishes on it without a pull request or the merge queue.
                string? pushRefused = ProtectedBranchPolicy.RefusalReason(vessel, null, pushBody.Branch, LandingModeEnum.MergeAndPush);
                if (pushRefused != null) { req.Http.Response.StatusCode = 409; return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Not pushed: " + pushRefused }; }

                VesselRepositoryTarget repo = await ResolveRepositoryAsync(vessel, ctx.UserId).ConfigureAwait(false);
                if (!repo.Found) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = repo.Error ?? "No repository found for this vessel" }; }

                try
                {
                    string? pushHeld = await SecretRefusalAsync(vessel, ctx.UserId, repo, pushBody.Branch!, vessel.DefaultBranch, null).ConfigureAwait(false);
                    if (pushHeld != null) { req.Http.Response.StatusCode = 409; return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = pushHeld }; }
                    await repo.Git!.PushLocalBranchAsync(repo.Path!, pushBody.Branch!).ConfigureAwait(false);
                    return new BranchPushResponse { VesselId = id, Branch = pushBody.Branch!, Pushed = true };
                }
                catch (Exception ex)
                {
                    req.Http.Response.StatusCode = 422;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.UnprocessableEntity, "Push failed: " + ex.Message);
                }
            },
            api => api
                .WithResponse(200, OpenApiJson.For<BranchPushResponse>("The pushed branch"))
                .WithTag("Vessels")
                .WithSummary("Push a vessel branch")
                .WithDescription("Pushes the named local branch to the vessel's remote.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The vessel's branch policy refuses it, or a commit holds the value of a secret (Error Conflict)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(422, OpenApiJson.For<ApiStatusErrorResponse>("Rejected by the remote (Error UnprocessableEntity)"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("Git service is not available (Error ServiceUnavailable)"))
                .WithRequestBody(OpenApiJson.BodyFor<BranchActionRequest>("Branch to push", true)));

            app.Post<BranchMergeRequest>("/api/v1/vessels/{id}/branches/merge", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }
                if (_git == null) { req.Http.Response.StatusCode = 503; return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Git service is not available"); }
                BranchMergeRequest mergeBody = JsonSerializer.Deserialize<BranchMergeRequest>(req.Http.Request.DataAsString, _jsonOptions) ?? new BranchMergeRequest();
                if (String.IsNullOrWhiteSpace(mergeBody.Source) || String.IsNullOrWhiteSpace(mergeBody.Target))
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Source and target are required" }; }

                string? mergeRefused = ProtectedBranchPolicy.RefusalReason(vessel, mergeBody.Source, mergeBody.Target, mergeBody.Push ? LandingModeEnum.MergeAndPush : LandingModeEnum.LocalMerge);
                if (mergeRefused != null) { req.Http.Response.StatusCode = 409; return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Not merged: " + mergeRefused }; }

                VesselRepositoryTarget repo = await ResolveRepositoryAsync(vessel, ctx.UserId).ConfigureAwait(false);
                if (!repo.Found) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = repo.Error ?? "No repository found for this vessel" }; }

                try
                {
                    string? mergeHeld = await MergeSecretRefusalAsync(vessel, ctx.UserId, repo, mergeBody.Source!, mergeBody.Target!, mergeBody.Push).ConfigureAwait(false);
                    if (mergeHeld != null) { req.Http.Response.StatusCode = 409; return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = mergeHeld }; }
                    await repo.Git!.MergeBranchesAsync(repo.Path!, mergeBody.Source!, mergeBody.Target!, mergeBody.Push).ConfigureAwait(false);

                    // A manual-landing mission whose branch was just merged is done: complete it now rather than on the
                    // next health check, so its page shows Complete when the operator returns to it.
                    if (_ManualLandingReconciler != null)
                    {
                        try { await _ManualLandingReconciler.ReconcileAsync(vessel.Id).ConfigureAwait(false); }
                        catch (Exception)
                        {
                            // The merge itself succeeded; the reconciler logs per-mission problems and the health check retries.
                        }
                    }

                    return new BranchMergeResponse { VesselId = id, Source = mergeBody.Source!, Target = mergeBody.Target!, Merged = true, Pushed = mergeBody.Push };
                }
                catch (Exception ex)
                {
                    req.Http.Response.StatusCode = 422;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.UnprocessableEntity, "Merge failed: " + ex.Message);
                }
            },
            api => api
                .WithResponse(200, OpenApiJson.For<BranchMergeResponse>("The merged branches"))
                .WithTag("Vessels")
                .WithSummary("Merge a vessel branch into another")
                .WithDescription("Merges the source branch into the target branch, optionally pushing the target.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The vessel's branch policy refuses it, or a commit holds the value of a secret (Error Conflict)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(422, OpenApiJson.For<ApiStatusErrorResponse>("Rejected by the remote (Error UnprocessableEntity)"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("Git service is not available (Error ServiceUnavailable)"))
                .WithRequestBody(OpenApiJson.BodyFor<BranchMergeRequest>("Branches to merge", true)));

            app.Get("/api/v1/vessels/{id}/readiness", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" };
                }

                string? explicitProfileId = NormalizeEmpty(QueryValueReader.Read(req.Query, "workflowProfileId"));
                string? environmentName = NormalizeEmpty(QueryValueReader.Read(req.Query, "environmentName"));
                bool includeWorkflowRequirements = ParseBoolean(QueryValueReader.Read(req.Query, "includeWorkflowRequirements"), true);

                CheckRunTypeEnum? checkType = null;
                string? checkTypeRaw = NormalizeEmpty(QueryValueReader.Read(req.Query, "checkType"));
                if (!String.IsNullOrWhiteSpace(checkTypeRaw))
                {
                    if (!Enum.TryParse(checkTypeRaw, true, out CheckRunTypeEnum parsedCheckType))
                    {
                        req.Http.Response.StatusCode = 400;
                        return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid checkType" };
                    }

                    checkType = parsedCheckType;
                }

                return await _readiness.EvaluateAsync(
                    ctx,
                    vessel,
                    explicitProfileId,
                    checkType,
                    environmentName,
                    includeWorkflowRequirements).ConfigureAwait(false);
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Get vessel readiness")
                .WithDescription("Returns readiness warnings and blocking issues for a vessel, optionally scoped to a requested workflow check.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("workflowProfileId", "Optional explicit workflow-profile override", false))
                .WithParameter(OpenApiParameterMetadata.Query("checkType", "Optional check type to evaluate as a preflight", false))
                .WithParameter(OpenApiParameterMetadata.Query("environmentName", "Optional environment name for deploy, rollback, smoke-test, or health-check readiness", false))
                .WithParameter(OpenApiParameterMetadata.Query("includeWorkflowRequirements", "When false, only vessel and repository basics are evaluated", false, OpenApiSchemaMetadata.Boolean()))
                .WithResponse(200, OpenApiJson.For<VesselReadinessResult>("Vessel readiness summary"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Get("/api/v1/vessels/{id}/landing-preview", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" };
                }

                string? sourceBranch = NormalizeEmpty(QueryValueReader.Read(req.Query, "sourceBranch"));
                return await _landingPreview.PreviewForVesselAsync(ctx, vessel, sourceBranch).ConfigureAwait(false);
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Preview landing readiness")
                .WithDescription("Predicts how Armada would land a branch for this vessel, including branch policy, check requirements, and likely blockers.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("sourceBranch", "Optional branch name to preview", false))
                .WithResponse(200, OpenApiJson.For<LandingPreviewResult>("Landing preview"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post<VesselBuildContextRequest>("/api/v1/vessels/{id}/build-context", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                if (_contextService == null)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, "Model Context building is not available on this server.");
                }

                string buildId = req.Parameters["id"];
                Vessel? buildVessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(buildId).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, buildId).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, buildId).ConfigureAwait(false);
                if (buildVessel == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" };
                }

                VesselBuildContextRequest request = JsonSerializer.Deserialize<VesselBuildContextRequest>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? new VesselBuildContextRequest();
                if (String.IsNullOrWhiteSpace(request.CaptainId))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "captainId is required." };
                }

                try
                {
                    Vessel updated = await _contextService.BuildAsync(buildVessel.Id, request.CaptainId, request.Notes, ctx.UserId).ConfigureAwait(false);
                    return (object)updated;
                }
                catch (TimeoutException ex)
                {
                    req.Http.Response.StatusCode = 504;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.GatewayTimeout, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Build or refine the vessel Model Context")
                .WithDescription("Launches the chosen captain in a worktree of the vessel repository to analyze it and write a Model Context document. Refines the existing context when one is present. Runs synchronously and can take several minutes.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<VesselBuildContextRequest>("Build context request", true))
                .WithResponse(200, OpenApiJson.For<Vessel>("Updated vessel with new Model Context"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Model context building is not available on this server (Error NotImplemented)"))
                .WithResponse(504, OpenApiJson.For<ApiStatusErrorResponse>("Model context build timed out (Error GatewayTimeout)")));

            app.Delete("/api/v1/vessels/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Vessel? vessel = ctx.IsAdmin
                    ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (vessel == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" }; }

                await CleanupVesselResourcesAsync(vessel).ConfigureAwait(false);

                if (ctx.IsAdmin)
                    await _database.Vessels.DeleteAsync(id).ConfigureAwait(false);
                else if (ctx.IsTenantAdmin)
                    await _database.Vessels.DeleteAsync(ctx.TenantId!, id).ConfigureAwait(false);
                else
                    await _database.Vessels.DeleteAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (BlackBoxHooks != null) await BlackBoxHooks.OnVesselDeletedAsync(id).ConfigureAwait(false);
                req.Http.Response.StatusCode = 204;
                return null;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Delete a vessel")
                .WithDescription("Deletes a vessel by ID.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Vessel ID (vsl_ prefix)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post<DeleteMultipleRequest>("/api/v1/vessels/delete/multiple", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                DeleteMultipleRequest? body = JsonSerializer.Deserialize<DeleteMultipleRequest>(req.Http.Request.DataAsString, _jsonOptions);
                if (body == null || body.Ids == null || body.Ids.Count == 0)
                    { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Ids is required and must not be empty" }; }
                CollectionLimits.RequireRequestItems(body.Ids, "Ids");

                DeleteMultipleResult result = new DeleteMultipleResult();
                foreach (string id in body.Ids)
                {
                    if (String.IsNullOrEmpty(id))
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                        continue;
                    }
                    Vessel? existing = ctx.IsAdmin
                        ? await _database.Vessels.ReadAsync(id).ConfigureAwait(false)
                        : ctx.IsTenantAdmin
                            ? await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                            : await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                    if (existing == null)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                        continue;
                    }

                    await CleanupVesselResourcesAsync(existing).ConfigureAwait(false);

                    if (ctx.IsAdmin)
                        await _database.Vessels.DeleteAsync(id).ConfigureAwait(false);
                    else if (ctx.IsTenantAdmin)
                        await _database.Vessels.DeleteAsync(ctx.TenantId!, id).ConfigureAwait(false);
                    else
                        await _database.Vessels.DeleteAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                    if (BlackBoxHooks != null) await BlackBoxHooks.OnVesselDeletedAsync(id).ConfigureAwait(false);
                    result.Deleted++;
                }

                await _emitEvent("vessel.batch_deleted", "Batch deleted " + result.Deleted + " vessels",
                    "vessel", null, null, null, null, null).ConfigureAwait(false);

                result.ResolveStatus();
                return (object)result;
            },
            api => api
                .WithTag("Vessels")
                .WithSummary("Batch delete multiple vessels")
                .WithDescription("Permanently deletes multiple vessels from the database by ID (at most 1000 Ids; more is 400 CollectionLimitExceeded). Returns a summary of deleted and skipped entries. This cannot be undone.")
                .WithRequestBody(OpenApiJson.BodyFor<DeleteMultipleRequest>("List of vessel IDs to delete"))
                .WithResponse(200, OpenApiJson.For<DeleteMultipleResult>("Delete result summary"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));
        }

        /// <summary>
        /// Cleans up filesystem and database resources associated with a vessel before deletion.
        /// Removes docks/worktrees, the bare repository, and cancels active missions.
        /// Cleanup failures are silently caught to avoid blocking the vessel delete.
        /// </summary>
        /// <summary>
        /// Cleans up ALL resources associated with a vessel. Throws on failure.
        /// </summary>
        private async Task CleanupVesselResourcesAsync(Vessel vessel)
        {
            List<string> errors = new List<string>();

            // Cancel and delete all missions
            List<Mission> missions = await _database.Missions.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
            foreach (Mission mission in missions)
            {
                if (mission.Status == Armada.Core.Enums.MissionStatusEnum.Pending
                    || mission.Status == Armada.Core.Enums.MissionStatusEnum.Assigned
                    || mission.Status == Armada.Core.Enums.MissionStatusEnum.InProgress
                    || mission.Status == Armada.Core.Enums.MissionStatusEnum.Review
                    || mission.Status == Armada.Core.Enums.MissionStatusEnum.Testing)
                {
                    Armada.Core.Enums.MissionStatusEnum statusBefore = mission.Status;
                    if (_Admiral != null)
                    {
                        // Stop the agent before the mission row goes away; a failed stop blocks the delete. The cancel
                        // records the single VesselDeleted entry.
                        try { await _Admiral.CancelMissionAsync(mission, BlackBoxOperatorCapture.VesselDeletedCancel(statusBefore, vessel, mission.VesselId, Armada.Server.WebSocket.WebSocketJson.CallerSurface)).ConfigureAwait(false); }
                        catch (InvalidOperationException ex) { errors.Add("Mission " + mission.Id + ": " + ex.Message); continue; }
                    }
                    else
                    {
                        mission.FailureKind = Armada.Core.Enums.MissionFailureKindEnum.OperatorAction;
                        mission.FailureReason = "Vessel deleted";
                        mission.CompletedUtc = DateTime.UtcNow;
                        await new Armada.Core.Services.MissionTransitions(_database).TryTransitionAsync(mission, new[] { statusBefore }, Armada.Core.Enums.MissionStatusEnum.Cancelled).ConfigureAwait(false);
                        await BlackBoxOperatorCapture.RecordVesselDeletedAsync(BlackBox, mission, statusBefore, vessel, Armada.Server.WebSocket.WebSocketJson.CallerSurface).ConfigureAwait(false);
                    }
                }
                try { await _database.Missions.DeleteAsync(mission.Id).ConfigureAwait(false); }
                catch (Exception ex) { errors.Add("Mission " + mission.Id + ": " + ex.Message); }
                try { await CascadeCleanup.RemoveEventsForMissionAsync(_database, mission.Id).ConfigureAwait(false); }
                catch (Exception ex) { errors.Add("Mission events " + mission.Id + ": " + ex.Message); }
            }

            // Remove telemetry events that referenced this vessel so they do not dangle.
            try { await CascadeCleanup.RemoveEventsForVesselAsync(_database, vessel.Id).ConfigureAwait(false); }
            catch (Exception ex) { errors.Add("Vessel events " + vessel.Id + ": " + ex.Message); }

            // Purge docks
            List<Dock> docks = await _database.Docks.EnumerateByVesselAsync(vessel.Id).ConfigureAwait(false);
            foreach (Dock dock in docks)
            {
                try
                {
                    if (_dockService != null)
                        await _dockService.PurgeAsync(dock.Id).ConfigureAwait(false);
                    else
                    {
                        if (!Hosted && !String.IsNullOrEmpty(dock.WorktreePath) && Directory.Exists(dock.WorktreePath))
                            DirectoryRemoval.Delete(dock.WorktreePath);
                        await _database.Docks.DeleteAsync(dock.Id).ConfigureAwait(false);
                    }
                }
                catch (Exception ex) { errors.Add("Dock " + dock.Id + ": " + ex.Message); }
            }

            // A hosted Admiral (2.0.0) has no docks or clones of its own, and vessel names are unique only per tenant, so
            // it never removes anything from its own disk for a vessel.
            if (Hosted) return;

            // Delete vessel dock directory
            // Only directories inside the managed docks and repos roots are ever removed (LocalPath and Name are
            // caller-controlled).
            string docksRoot = _settings?.DocksDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".armada", "docks");
            string reposRoot = _settings?.ReposDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".armada", "repos");
            string vesselDockDir = Path.Combine(docksRoot, vessel.Name);
            if (Directory.Exists(vesselDockDir))
            {
                if (!ManagedPaths.IsStrictlyUnder(vesselDockDir, docksRoot))
                    errors.Add("Dock dir left in place (outside the managed docks directory): " + vesselDockDir);
                else
                {
                    try { DirectoryRemoval.Delete(vesselDockDir); }
                    catch (Exception ex) { errors.Add("Dock dir: " + ex.Message); }
                }
            }

            // Delete bare repo
            if (!String.IsNullOrEmpty(vessel.LocalPath) && Directory.Exists(vessel.LocalPath))
            {
                if (!ManagedPaths.IsStrictlyUnder(vessel.LocalPath, reposRoot))
                    errors.Add("Bare repo left in place (outside the managed repos directory): " + vessel.LocalPath);
                else
                {
                    try { DirectoryRemoval.Delete(vessel.LocalPath); }
                    catch (Exception ex) { errors.Add("Bare repo: " + ex.Message); }

                    if (Directory.Exists(vessel.LocalPath))
                        errors.Add("Bare repo still exists after deletion: " + vessel.LocalPath);
                }
            }

            // Log warnings but don't block deletion -- orphan filesystem cleanup
            // can happen on next server restart. The vessel DB record must be deleted.
        }

        /// <summary>
        /// Run a git command on a host and return stdout.
        /// </summary>
        private async Task<VesselGitStatusResponse> ReadGitStatusAsync(Vessel vessel, string? userId)
        {
            // The working directory on the Admiral host, or the vessel's checkout on a connected Harbor.
            IHostCommandExecutor commands = new LocalHostCommandExecutor();
            string? workingDirectory = vessel.WorkingDirectory;
            if (Hosted || String.IsNullOrEmpty(workingDirectory) || !Directory.Exists(workingDirectory))
            {
                VesselHostResolution? resolution = _Hosts != null ? await _Hosts.TryResolveAsync(vessel, userId).ConfigureAwait(false) : null;
                if (resolution?.Host == null)
                    return new VesselGitStatusResponse { VesselId = vessel.Id, Error = resolution?.Message ?? "No working directory configured or directory does not exist" };
                commands = resolution.Host.Commands;
                workingDirectory = resolution.Host.WorkingDirectory;
            }

            try
            {
                string baseBranch = vessel.DefaultBranch ?? "main";

                // Fetch latest from remote (silent, best-effort)
                try { await RunGitCommandAsync(commands, workingDirectory!, "fetch", "origin", "--quiet").ConfigureAwait(false); }
                catch { /* ignore fetch failures -- offline or no remote */ }

                string aheadStr = await RunGitCommandAsync(commands, workingDirectory!, "rev-list", "--count", "origin/" + baseBranch + "..HEAD").ConfigureAwait(false);
                string behindStr = await RunGitCommandAsync(commands, workingDirectory!, "rev-list", "--count", "HEAD..origin/" + baseBranch).ConfigureAwait(false);

                int.TryParse(aheadStr.Trim(), out int ahead);
                int.TryParse(behindStr.Trim(), out int behind);

                return new VesselGitStatusResponse { VesselId = vessel.Id, CommitsAhead = ahead, CommitsBehind = behind };
            }
            catch (Exception ex)
            {
                return new VesselGitStatusResponse { VesselId = vessel.Id, Error = "Git error: " + ex.Message };
            }
        }

        private static async Task<string> RunGitCommandAsync(IHostCommandExecutor commands, string workingDirectory, params string[] args)
        {
            HostCommandResult result = await commands.RunAsync(new HostCommandRequest
            {
                Executable = "git",
                WorkingDirectory = workingDirectory,
                Arguments = new List<string>(args),
                TimeoutMs = 60000
            }).ConfigureAwait(false);
            if (result.TimedOut) throw new InvalidOperationException("git timed out");
            if (result.ExitCode != 0) throw new InvalidOperationException("git exited with code " + result.ExitCode + ": " + result.StandardError.Trim());
            return result.StandardOutput;
        }

        private static string DefaultBranchOf(Vessel vessel)
        {
            return String.IsNullOrWhiteSpace(vessel.DefaultBranch) ? "main" : vessel.DefaultBranch.Trim();
        }

        private static bool TryParseDay(string value, out DateTime day)
        {
            return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
        }

        /// <summary>
        /// Parse the history before filter (an exclusive instant) into git's inclusive --until bound in Unix seconds:
        /// commit dates are whole seconds, so "strictly before T" is "at or before ceil(T) - 1".
        /// </summary>
        private static bool TryParseBefore(string value, out long untilUnixSeconds)
        {
            untilUnixSeconds = 0;
            DateTimeOffset instant;
            if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime day))
            {
                instant = new DateTimeOffset(day, TimeSpan.Zero);
            }
            else if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out instant))
            {
                return false;
            }

            long milliseconds = instant.ToUnixTimeMilliseconds();
            long ceilingSeconds = milliseconds / 1000L + (milliseconds % 1000L > 0 ? 1L : 0L);
            untilUnixSeconds = ceilingSeconds - 1L;
            return true;
        }

        private static VesselCommitActivity EmptyActivity(string vesselId, string branch, DateTime from, DateTime to, int offset, string error)
        {
            VesselCommitActivity activity = new VesselCommitActivity();
            activity.VesselId = vesselId;
            activity.Branch = branch;
            activity.From = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            activity.To = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            activity.UtcOffsetMinutes = offset;
            for (DateTime day = from; day <= to; day = day.AddDays(1))
                activity.Days.Add(new VesselCommitActivityDay { Date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
            activity.Error = error;
            return activity;
        }

        private static string? NormalizeEmpty(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool ParseBoolean(string? value, bool defaultValue)
        {
            if (String.IsNullOrWhiteSpace(value)) return defaultValue;
            return Boolean.TryParse(value, out bool parsed) ? parsed : defaultValue;
        }
    }
}
