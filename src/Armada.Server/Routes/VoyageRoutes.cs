namespace Armada.Server.Routes
{
    using System.Diagnostics;
    using System.Text.Json;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Server;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Responses;
    using Armada.Server.WebSocket;
    using SyslogLogging;

    /// <summary>
    /// REST API routes for voyage management.
    /// </summary>
    public class VoyageRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly IAdmiralService _admiral;
        private readonly Func<string, string, string?, string?, string?, string?, string?, string?, Task> _emitEvent;
        private readonly ArmadaWebSocketHub? _webSocketHub;
        private readonly LoggingModule _logging;
        private readonly ObjectiveService _objectives;
        private readonly IMissionService? _missionService;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly VoyageBlockerExplainer _blockers;

        /// <summary>Most voyages a page explains when it asks for includeBlockers (100).</summary>
        public const int MaxBlockerPageSize = 100;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="admiral">Admiral coordination service.</param>
        /// <param name="emitEvent">Event broadcast callback.</param>
        /// <param name="webSocketHub">WebSocket hub for real-time notifications.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="objectives">Objective linkage service.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        /// <param name="missionService">Mission service, used to explain why Pending missions wait (optional).</param>
        public VoyageRoutes(
            DatabaseDriver database,
            IAdmiralService admiral,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEvent,
            ArmadaWebSocketHub? webSocketHub,
            LoggingModule logging,
            ObjectiveService objectives,
            JsonSerializerOptions jsonOptions,
            IMissionService? missionService = null)
        {
            _missionService = missionService;
            _database = database;
            _admiral = admiral;
            _emitEvent = emitEvent;
            _webSocketHub = webSocketHub;
            _logging = logging;
            _objectives = objectives;
            _jsonOptions = jsonOptions;
            _blockers = new VoyageBlockerExplainer(database, missionService);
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
            // Voyages
            app.Get("/api/v1/voyages", async (ApiRequest req) =>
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
                EnumerationResult<Voyage> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Voyages.EnumerateAsync(q), (t, q) => _database.Voyages.EnumerateAsync(t, q), (t, u, q) => _database.Voyages.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("List all voyages")
                .WithDescription("Returns all voyages, optionally filtered by status (Active, Complete, Cancelled).")
                .WithParameter(OpenApiParameterMetadata.Query("status", "Filter by voyage status", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Voyage>>("Paginated voyage list")));

            app.Post<EnumerationQuery>("/api/v1/voyages/enumerate", async (ApiRequest req) =>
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
                EnumerationResult<Voyage> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Voyages.EnumerateAsync(q), (t, q) => _database.Voyages.EnumerateAsync(t, q), (t, u, q) => _database.Voyages.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Enumerate voyages")
                .WithDescription("Paginated enumeration of voyages with optional filtering and sorting.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Enumeration query", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Voyage>>("Paginated voyage list")));

            app.Post<EnumerationQuery>("/api/v1/voyages/progress/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                bool includeBlockers = IncludeBlockers(req);
                // A page size over the maximum is lowered, as on every list.
                if (includeBlockers && query.Limit > MaxBlockerPageSize) query.MaxResults = MaxBlockerPageSize;
                try
                {
                    EnumerationResult<VoyageProgress> page = await VoyageProgressReader.EnumerateAsync(_database, ctx, query).ConfigureAwait(false);
                    if (includeBlockers)
                        foreach (VoyageProgress progress in page.Objects) progress.Blockers = await _blockers.ExplainAsync(progress.Voyage).ConfigureAwait(false);
                    return page;
                }
                catch (ArgumentException ex) when (!(ex is CollectionLimitExceededException || ex is PagingException))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(ex) };
                }
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Enumerate voyage progress")
                .WithDescription("One page of voyages with mission counts (VoyageProgress), paged in the database. With no status filter the view is the active voyages: InProgress first, then Open, newest first within each (the voyages the status snapshot counts in ActiveVoyages). A status filter selects one voyage status. Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, status, order). The missions of a voyage are read with POST /api/v1/missions/enumerate and voyageId. With the querystring includeBlockers=true each voyage carries Blockers (VoyageBlockerReport); the page size is then at most 100 (400 above).")
                .WithParameter(OpenApiParameterMetadata.Query("includeBlockers", "true to add each voyage's Blockers (VoyageBlockerReport); maxResults at most 100", false))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and filters", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<VoyageProgress>>("One page of voyage progress"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Post<VoyageRequest>("/api/v1/voyages", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                RemovedRequestNames.EnsureNone(req.Http.Request.DataAsString);
                VoyageRequest voyageReq = JsonSerializer.Deserialize<VoyageRequest>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as VoyageRequest.");
                List<MissionDescription> missions = new List<MissionDescription>();
                if (voyageReq.Missions != null)
                {
                    foreach (MissionRequest m in voyageReq.Missions)
                    {
                        missions.Add(new MissionDescription(m.Title, m.Description) { Tier = m.Tier, RequestedCaptainId = m.RequestedCaptainId, CaptainTarget = m.CaptainTarget, Key = m.Key, ParentKey = m.ParentKey, StartFromMissionId = m.StartFromMissionId, BranchStrategy = m.BranchStrategy, OwnedPaths = m.OwnedPaths, Employee = String.IsNullOrWhiteSpace(m.Employee) ? null : m.Employee.Trim(), Duty = m.Duty, Mode = m.Mode ?? MissionModeEnum.Implementation, Estimate = m.Estimate, Verifier = String.IsNullOrWhiteSpace(m.Verifier) ? null : m.Verifier.Trim(), WorkspaceKind = m.WorkspaceKind, Workspace = m.Workspace });
                    }
                }

                // One creation path for every surface (RS-4.1): validation, caller scope (a vessel or objective the caller
                // cannot see is 404), pipeline, playbooks, hierarchy, and objective linking.
                Voyage voyage;
                try
                {
                    CaptainTargetDefaults.Apply(missions, voyageReq.CaptainTarget);
                    voyage = await _admiral.CreateVoyageAsync(ctx, new VoyageCreationRequest
                    {
                        Title = voyageReq.Title,
                        Description = voyageReq.Description,
                        VesselId = voyageReq.VesselId,
                        Missions = missions,
                        PipelineId = voyageReq.PipelineId,
                        PipelineName = voyageReq.Pipeline,
                        SelectedPlaybooks = voyageReq.SelectedPlaybooks ?? new List<SelectedPlaybook>(),
                        CaptainOverrides = voyageReq.CaptainAssignments ?? new List<CaptainAssignmentOverride>(),
                        LandingMode = voyageReq.LandingMode,
                        ApprovalOptions = voyageReq.ApprovalOptions,
                        IsEvaluation = voyageReq.IsEvaluation,
                        ObjectiveId = voyageReq.ObjectiveId,
                        AllowBareVoyage = voyageReq.Draft
                    }).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex)) { return RouteErrorMapper.ToResponse(req, ex); }

                req.Http.Response.StatusCode = 201;
                return voyage;
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Create a voyage")
                .WithDescription("Creates a voyage and dispatches its missions to the target vessel. It needs VesselId and at least one mission; with Draft true it is created empty, and its missions are added later with POST /api/v1/missions and VoyageId. A mission can name a Key, and a later mission can name it as ParentKey to become its child (it starts once the parent's last stage finishes; BranchStrategy sets whether it continues or forks the parent's branch). An unknown or later ParentKey returns 400 and creates nothing. Each mission may carry a CaptainTarget (Captain, Login or Runtime with optional Model, Strategy and Strict); a voyage-level CaptainTarget applies to every mission that names neither a target nor RequestedCaptainId; CaptainAssignments rows may name CaptainId, LoginId or Runtime (with Model and Strategy) and StrictCaptain. An invalid target is 400.")
                .WithRequestBody(OpenApiJson.BodyFor<VoyageRequest>("Voyage with missions", true))
                .WithResponse(201, OpenApiJson.For<Voyage>("Created voyage"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/voyages/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Voyage? voyage = ctx.IsAdmin
                    ? await _database.Voyages.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Voyages.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Voyages.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (voyage == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Voyage not found" }; }
                voyage.SelectedPlaybooks = await _database.Playbooks.GetVoyageSelectionsAsync(id).ConfigureAwait(false);
                voyage.CaptainAssignments = await _database.Voyages.ReadCaptainAssignmentsAsync(id).ConfigureAwait(false);
                VoyageProgress result = await VoyageProgressReader.ReadAsync(_database, voyage).ConfigureAwait(false);
                if (IncludeBlockers(req)) result.Blockers = await _blockers.ExplainAsync(voyage).ConfigureAwait(false);
                return (object)result;
            },
            api => api
                .WithResponse(200, OpenApiJson.For<VoyageProgress>("The voyage with mission counts"))
                .WithTag("Voyages")
                .WithSummary("Get a voyage")
                .WithDescription("Returns a voyage with counts of its missions (VoyageProgress: TotalMissions, CompletedMissions, FailedMissions, InProgressMissions, MissionCountsByStatus, VesselId, VesselCount). The missions are not embedded: read them one page at a time with GET /api/v1/missions?voyageId= or POST /api/v1/missions/enumerate with VoyageId; a Pending mission's AssignmentBlocker comes from GET /api/v1/missions/{id}. With includeBlockers=true the voyage carries Blockers (VoyageBlockerReport, as GET /api/v1/voyages/{id}/blockers).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Voyage ID (vyg_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("includeBlockers", "true to add Blockers (VoyageBlockerReport)", false))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/voyages/{id}/blockers", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Voyage? voyage = ctx.IsAdmin
                    ? await _database.Voyages.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Voyages.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Voyages.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (voyage == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Voyage not found" }; }
                return (object)await _blockers.ExplainAsync(voyage).ConfigureAwait(false);
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Why a voyage is not finished")
                .WithDescription("Every blocker of the voyage (VoyageBlockerReport), computed from current state: one per unfinished stage that is not simply running, with its reason (WaitingForCapacity, WaitingOnDependency, HeldForReview, AwaitingLanding, LandingInProgress, LandingFailed, BackingOff, OverBudget, PausedForPerson, RecoveryPending, NoEligibleCaptain, Unknown), since when, an estimate when computable, a sentence, and suggested actions (each an existing mission endpoint). The stage holding the voyage longest comes first; stages that only wait on another stage come after. A finished voyage has none. Read only.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Voyage ID (vyg_ prefix)"))
                .WithResponse(200, OpenApiJson.For<VoyageBlockerReport>("The voyage's blockers"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put<LandingModeChangeRequest>("/api/v1/voyages/{id}/landing-mode", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Voyage? existing = ctx.IsAdmin
                    ? await _database.Voyages.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Voyages.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Voyages.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Voyage not found" }; }
                LandingModeChangeRequest? change;
                try { change = JsonSerializer.Deserialize<LandingModeChangeRequest>(req.Http.Request.DataAsString, _jsonOptions); }
                catch (JsonException)
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Supply LandingMode as None, LocalMerge, MergeAndPush, PullRequest, MergeQueue, or null to inherit." }; }
                if (change == null || change.LandingMode.HasValue && !Enum.IsDefined(change.LandingMode.Value))
                { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Unknown landing mode." }; }
                if (change.LandingMode == LandingModeEnum.LocalMerge)
                {
                    List<MissionSummary> missions = await _database.Missions.EnumerateSummariesByVoyageAsync(existing.Id).ConfigureAwait(false);
                    foreach (string vesselId in missions.Where(m => !String.IsNullOrEmpty(m.VesselId)).Select(m => m.VesselId!).Distinct())
                    {
                        Vessel? vessel = await _database.Vessels.ReadAsync(vesselId).ConfigureAwait(false);
                        if (vessel == null || String.IsNullOrWhiteSpace(vessel.WorkingDirectory) || String.IsNullOrWhiteSpace(vessel.LocalPath))
                        { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Local Merge needs a working directory and local path on every vessel in the voyage." }; }
                    }
                }
                // Read again: the voyage may have settled while its vessels were checked, and the whole row is written.
                existing = await _database.Voyages.ReadAsync(existing.Id).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Voyage not found" }; }
                existing.LandingMode = change.LandingMode;
                // Configuration only: no mission transition, landing dispatch, or release of a landing hold.
                await _database.Voyages.UpdateAsync(existing).ConfigureAwait(false);
                await _emitEvent("voyage.landing_mode_changed", "Landing mode changed to " + (change.LandingMode?.ToString() ?? "Inherited"),
                    null, existing.Id, null, null, existing.TenantId, existing.UserId).ConfigureAwait(false);
                return (object)change;
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Set voyage landing mode")
                .WithDescription("Changes only the voyage landing mode. LandingMode is required; null inherits. Does not land finished work or release held landings. Use the existing mission Land action afterwards. LocalMerge requires a working directory and local path on the affected vessels.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Voyage ID"))
                .WithRequestBody(OpenApiJson.BodyFor<LandingModeChangeRequest>("Landing mode override, or null to inherit", true))
                .WithResponse(200, OpenApiJson.For<LandingModeChangeRequest>("Saved landing mode"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/voyages/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Voyage? voyage = ctx.IsAdmin
                    ? await _database.Voyages.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Voyages.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Voyages.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (voyage == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Voyage not found" }; }
                VoyageCancelResult cancel = await VoyageCancellation.CancelAsync(_database, _admiral, voyage, ctx.IsAdmin ? null : ctx.TenantId).ConfigureAwait(false);
                // Broadcast voyage and mission cancellations for dashboard toast notifications
                if (_webSocketHub != null)
                {
                    _webSocketHub.BroadcastVoyageChange(cancel.Voyage, VoyageStatusEnum.Cancelled.ToString());
                    foreach (Mission cm in cancel.Cancelled)
                    {
                        _webSocketHub.BroadcastMissionChange(cm, MissionStatusEnum.Cancelled.ToString());
                    }
                }

                return (object)cancel;
            },
            api => api
                .WithResponse(200, OpenApiJson.For<VoyageCancelResult>("The cancelled voyage with counts"))
                .WithTag("Voyages")
                .WithSummary("Cancel a voyage")
                .WithDescription("Cancels a voyage and its Pending, Assigned, and Blocked missions. Returns the voyage with CancelledMissions and NotCancelledMissions counts (and FirstNotCancelledReason), and names the missions that go on (ContinuingMissions, Continuing); which missions remain is read through the missions enumeration filtered by voyageId and status.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Voyage ID (vyg_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/voyages/{id}/purge", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Voyage? voyage = ctx.IsAdmin
                    ? await _database.Voyages.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Voyages.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Voyages.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (voyage == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Voyage not found" }; }

                // Block deletion of active voyages
                if (voyage.Status == VoyageStatusEnum.Open || voyage.Status == VoyageStatusEnum.InProgress)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Cannot delete voyage while status is " + voyage.Status + ". Cancel the voyage first." };
                }

                List<Mission> missions = ctx.IsAdmin
                    ? await _database.Missions.EnumerateByVoyageAsync(id).ConfigureAwait(false)
                    : await _database.Missions.EnumerateByVoyageAsync(ctx.TenantId!, id).ConfigureAwait(false);

                // Block deletion if any missions are actively assigned or in progress
                List<Mission> activeMissions = missions.Where(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress).ToList();
                if (activeMissions.Count > 0)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Cannot delete voyage with " + activeMissions.Count + " active mission(s) in Assigned or InProgress status. Cancel or complete them first." };
                }

                // Cascade delete all missions in this voyage, and the telemetry events that referenced them.
                foreach (Mission m in missions)
                {
                    await _database.Missions.DeleteAsync(m.Id).ConfigureAwait(false);
                    await CascadeCleanup.RemoveEventsForMissionAsync(_database, m.Id).ConfigureAwait(false);
                }

                // Delete the voyage itself
                await _database.Voyages.DeleteAsync(id).ConfigureAwait(false);

                // Remove telemetry events that referenced this voyage so they do not dangle.
                await CascadeCleanup.RemoveEventsForVoyageAsync(_database, id).ConfigureAwait(false);

                await _emitEvent("voyage.deleted", "Voyage " + id + " permanently deleted with " + missions.Count + " missions",
                    "voyage", id, null, null, null, null).ConfigureAwait(false);

                return (object)new VoyageDeleteResult { Status = "deleted", VoyageId = id, MissionsDeleted = missions.Count };
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Permanently delete a voyage")
                .WithDescription("Permanently deletes a voyage and all its associated missions from the database. This cannot be undone. Blocked if voyage is Open/InProgress or has active missions.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Voyage ID (vyg_ prefix)"))
                .WithResponse(200, OpenApiJson.For<VoyageDeleteResult>("Deleted voyage and missions"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Voyage cannot be deleted while active")));

            app.Post<DeleteMultipleRequest>("/api/v1/voyages/delete/multiple", async (ApiRequest req) =>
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
                try { body.RequireWithinLimit(); }
                catch (CollectionLimitExceededException limit) { return RouteErrorMapper.LimitExceeded(req, limit); }

                DeleteMultipleResult result = new DeleteMultipleResult();
                foreach (string id in body.Ids)
                {
                    if (String.IsNullOrEmpty(id))
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                        continue;
                    }
                    Voyage? voyage = ctx.IsAdmin
                        ? await _database.Voyages.ReadAsync(id).ConfigureAwait(false)
                        : ctx.IsTenantAdmin
                            ? await _database.Voyages.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                            : await _database.Voyages.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                    if (voyage == null)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                        continue;
                    }
                    if (voyage.Status == VoyageStatusEnum.Open || voyage.Status == VoyageStatusEnum.InProgress)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete voyage while status is " + voyage.Status + ". Cancel the voyage first."));
                        continue;
                    }
                    List<Mission> missions = ctx.IsAdmin
                        ? await _database.Missions.EnumerateByVoyageAsync(id).ConfigureAwait(false)
                        : await _database.Missions.EnumerateByVoyageAsync(ctx.TenantId!, id).ConfigureAwait(false);
                    List<Mission> activeMissions = missions.Where(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress).ToList();
                    if (activeMissions.Count > 0)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete voyage with " + activeMissions.Count + " active mission(s). Cancel or complete them first."));
                        continue;
                    }
                    foreach (Mission m in missions)
                    {
                        await _database.Missions.DeleteAsync(m.Id).ConfigureAwait(false);
                    }
                    await _database.Voyages.DeleteAsync(id).ConfigureAwait(false);
                    result.Deleted++;
                }

                await _emitEvent("voyage.batch_deleted", "Batch deleted " + result.Deleted + " voyages",
                    "voyage", null, null, null, null, null).ConfigureAwait(false);

                result.ResolveStatus();
                return (object)result;
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Batch delete multiple voyages")
                .WithDescription("Permanently deletes multiple voyages and their associated missions from the database by ID (at most 1000 ids; more is a 400 with Data.Code CollectionLimitExceeded). Voyages that are Open/InProgress or have active missions are skipped. Returns a summary of deleted and skipped entries. This cannot be undone.")
                .WithRequestBody(OpenApiJson.BodyFor<DeleteMultipleRequest>("List of voyage IDs to delete"))
                .WithResponse(200, OpenApiJson.For<DeleteMultipleResult>("Delete result summary"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));
        }

        private static bool IncludeBlockers(ApiRequest req)
        {
            string? value = QueryValueReader.Read(req.Query, "includeBlockers");
            return !String.IsNullOrEmpty(value) && Boolean.TryParse(value, out bool include) && include;
        }
    }
}
