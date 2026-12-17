namespace Armada.Server.Routes
{
    using System.Diagnostics;
    using System.IO;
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
    using Armada.Core.Settings;
    using Armada.Server.OpenApi;
    using Armada.Server.Responses;

    /// <summary>
    /// REST API routes for captain management.
    /// </summary>
    public class CaptainRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly IAdmiralService _admiral;
        private readonly ArmadaSettings _settings;
        private readonly AgentLifecycleHandler _agentLifecycle;
        private readonly CaptainToolService _captainTools;
        private readonly Func<string, string, string?, string?, string?, string?, string?, string?, Task> _emitEvent;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly PlanningSessionCoordinator? _planningSessions;
        private readonly ObjectiveRefinementCoordinator? _objectiveRefinementSessions;

        /// <summary>
        /// Invoked after a captain create or update stored a usage capture configuration that differs from the
        /// previous one, so in-flight captures computed under the old configuration are discarded and schedules rebuild.
        /// </summary>
        public Func<Task>? OnUsageCaptureConfigurationChanged { get; set; }

        /// <summary>
        /// Optional resolver that fills <see cref="Captain.HarborUpdateRecommended"/> on captain reads (list, enumerate, get).
        /// </summary>
        public CaptainHarborUpdateResolver? HarborUpdates { get; set; }

        /// <summary>
        /// Optional runtime login access that fills <see cref="Captain.Login"/> on captain reads (list, enumerate, get) for
        /// captains bound to a login.
        /// </summary>
        public RuntimeLoginAccessService? RuntimeLogins { get; set; }

        /// <summary>
        /// Observed stage speed per captain and employee (R17-5.17), shared with routing so both read one cache. Null uses a
        /// private instance.
        /// </summary>
        public StageSpeedService? StageSpeeds { get; set; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="admiral">Admiral coordination service.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="agentLifecycle">Agent lifecycle handler used for model validation.</param>
        /// <param name="captainTools">Captain tool availability service.</param>
        /// <param name="emitEvent">Event broadcast callback.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        /// <param name="planningSessions">Optional planning session coordinator for captain-planning ownership handoff.</param>
        /// <param name="objectiveRefinementSessions">Optional objective refinement coordinator for captain-refinement ownership handoff.</param>
        public CaptainRoutes(
            DatabaseDriver database,
            IAdmiralService admiral,
            ArmadaSettings settings,
            AgentLifecycleHandler agentLifecycle,
            CaptainToolService captainTools,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEvent,
            JsonSerializerOptions jsonOptions,
            PlanningSessionCoordinator? planningSessions = null,
            ObjectiveRefinementCoordinator? objectiveRefinementSessions = null)
        {
            _database = database;
            _admiral = admiral;
            _settings = settings;
            _agentLifecycle = agentLifecycle;
            _captainTools = captainTools;
            _emitEvent = emitEvent;
            _jsonOptions = jsonOptions;
            _planningSessions = planningSessions;
            _objectiveRefinementSessions = objectiveRefinementSessions;
        }

        private async Task<string> ReadFileSharedAsync(string path)
        {
            using FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using StreamReader reader = new StreamReader(fs);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        private async Task<string[]> ReadLinesSharedAsync(string path)
        {
            List<string> lines = new List<string>();
            using FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using StreamReader reader = new StreamReader(fs);
            string? line;
            while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                lines.Add(line);
            }
            return lines.ToArray();
        }

        private async Task<object?> DescribeCaptainToolsAsync(ApiRequest req, Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, CaptainToolsQuery query)
        {
            AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
            {
                req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
            }

            string id = req.Parameters["id"];
            Captain? captain = ctx.IsAdmin
                ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                : ctx.IsTenantAdmin
                    ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                    : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
            if (captain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }
            try
            {
                return await _captainTools.DescribeAsync(captain, query).ConfigureAwait(false);
            }
            catch (CollectionLimitExceededException ex)
            {
                return RouteErrorMapper.LimitExceeded(req, ex);
            }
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
            // Captains
            app.Get("/api/v1/captains", async (ApiRequest req) =>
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
                EnumerationResult<Captain> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Captains.EnumerateAsync(q), (t, q) => _database.Captains.EnumerateAsync(t, q), (t, u, q) => _database.Captains.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                if (HarborUpdates != null) await HarborUpdates.ApplyAsync(result.Objects).ConfigureAwait(false);
                if (RuntimeLogins != null) await RuntimeLogins.ApplySummariesAsync(result.Objects).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("List all captains")
                .WithDescription("Returns all registered captains (AI agents) with their current state. The loginId query parameter returns only captains bound to that runtime login; each bound captain carries a Login summary.")
                .WithParameter(OpenApiParameterMetadata.Query("loginId", "Only captains bound to this runtime login (rlg_ prefix)", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Captain>>("Paginated captain list"))
                .WithSecurity("ApiKey"));

            app.Post<EnumerationQuery>("/api/v1/captains/enumerate", async (ApiRequest req) =>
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
                EnumerationResult<Captain> result = await Armada.Core.Models.EnumerationScope.EnumerateScopedAsync(ctx, query, q => _database.Captains.EnumerateAsync(q), (t, q) => _database.Captains.EnumerateAsync(t, q), (t, u, q) => _database.Captains.EnumerateAsync(t, u, q)).ConfigureAwait(false);
                if (HarborUpdates != null) await HarborUpdates.ApplyAsync(result.Objects).ConfigureAwait(false);
                if (RuntimeLogins != null) await RuntimeLogins.ApplySummariesAsync(result.Objects).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Enumerate captains")
                .WithDescription("Paginated enumeration of captains with optional filtering and sorting. LoginId returns only captains bound to that runtime login. Each captain bound to a login carries a Login summary (name, runtime, host, account email per RuntimeLogins.IdentityDisplay, status).")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Enumeration query", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Captain>>("One page"))
                .WithSecurity("ApiKey"));

            app.Post<Captain>("/api/v1/captains", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                RemovedRequestNames.EnsureNone(req.Http.Request.DataAsString);
                Captain captain = JsonSerializer.Deserialize<Captain>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Captain.");
                captain.MaxConcurrency = captain.MaxConcurrencySpecified
                    ? ConcurrencyClamp.CaptainLimit(captain.MaxConcurrency, _settings.Concurrency.MaxCaptainConcurrency)
                    : CaptainConcurrencyDefaults.For(captain.Runtime, _settings.Concurrency);
                EntityUpdateMerger.ResetCaptainOperationalState(captain);
                captain.TenantId = ctx.TenantId;
                captain.UserId = ctx.UserId;
                EntityUpdateMerger.NormalizeCaptainRuntimeOptions(captain);
                string? createUsageError = await CaptainUsageCaptureValidator.ValidateAsync(_database, captain, _settings.HostedMode).ConfigureAwait(false);
                if (createUsageError != null)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = createUsageError };
                }
                Armada.Core.ApiSurface.RemovedNotice? captainRemovedOption = RemovedMuxConfigDirectory.Refusal(captain);
                if (captainRemovedOption != null)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = captainRemovedOption.ToMessage(), Data = captainRemovedOption };
                }
                try
                {
                    await RuntimeLoginBindingValidator.ValidateAsync(_database, captain, default, true).ConfigureAwait(false);
                }
                catch (RuntimeLoginMismatchException loginEx)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(loginEx), Data = loginEx.ToErrorDetail() };
                }
                CaptainModelValidationFailure? createValidationError = await _agentLifecycle.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                if (createValidationError != null)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = createValidationError.Message, Data = createValidationError };
                }
                await DuplicateEntityGuard.EnsureCaptainNameAvailableAsync(_database, captain).ConfigureAwait(false);
                await TenantEntitlementGuard.EnsureCanCreateAsync(_database, captain.TenantId, TenantLimitKindEnum.Captains).ConfigureAwait(false);
                captain = await _database.Captains.CreateAsync(captain).ConfigureAwait(false);
                if (captain.UsageCaptureActive && OnUsageCaptureConfigurationChanged != null)
                    await OnUsageCaptureConfigurationChanged().ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return captain;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Create a captain")
                .WithDescription("Registers a new captain (AI agent).")
                .WithRequestBody(OpenApiJson.BodyFor<Captain>("Captain data", true))
                .WithResponse(201, OpenApiJson.For<Captain>("Created captain"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A captain with that name already exists (Data: DuplicateEntityErrorDetail)"))
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/captains/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Captain? captain = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (captain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }
                if (HarborUpdates != null) await HarborUpdates.ApplyAsync(new List<Captain> { captain }).ConfigureAwait(false);
                if (RuntimeLogins != null) await RuntimeLogins.ApplySummariesAsync(new List<Captain> { captain }).ConfigureAwait(false);
                return (object)captain;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Get a captain")
                .WithDescription("Returns a single captain by ID.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithResponse(200, OpenApiJson.For<Captain>("Captain details"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/captains/{id}/first-response", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Captain? captain = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (captain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }
                return (object)await new FirstResponseObservationService(_database, _settings).ObserveCaptainAsync(captain.Id).ConfigureAwait(false);
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Observed first-response time of a captain")
                .WithDescription("Returns the observed time to first response (p50, p95, max) over the captain's most recent stage attempts (FirstResponseObservationWindow, default 50). Display only: shown next to the captain's first-response timeout; nothing changes a setting automatically.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithResponse(200, OpenApiJson.For<FirstResponseObservation>("Observed first-response time"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/captains/{id}/stage-speed", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Captain? captain = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (captain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }
                string? employee = QueryValueReader.Read(req.Query, "employee");
                if (!TryReadDuty(req, out DutyEnum? duty)) return InvalidDuty(req);
                return (object)await Speeds().ReadCaptainAsync(captain.TenantId, captain.Id, employee, duty).ConfigureAwait(false);
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Observed stage speed of a captain")
                .WithDescription("Returns the captain's observed stage duration per employee (p50, p95, samples) over its most recent completed stages (StageDurationObservationWindow, default 50), with the fleet median and a Slow flag when its p50 is more than 5 times the fleet median. Routing breaks ties by it and the Fastest strategy ranks by it.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("employee", "Employee ID or name", false))
                .WithParameter(OpenApiParameterMetadata.Query("duty", "Duty, for example Build or Judge", false))
                .WithResponse(200, OpenApiJson.For<CaptainStageSpeed>("Observed stage speed"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/stage-speed", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string? employee = QueryValueReader.Read(req.Query, "employee");
                if (!TryReadDuty(req, out DutyEnum? duty)) return InvalidDuty(req);
                return (object)await Speeds().ReadAsync(ctx.IsAdmin ? null : ctx.TenantId, employee, duty).ConfigureAwait(false);
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Observed stage speed of every captain")
                .WithDescription("Returns the observed stage duration per employee of every captain with completed stages in the caller's tenant (every tenant for an administrator): p50, p95, samples, the fleet median per employee and a Slow flag when a captain's p50 is more than 5 times it. The captain list shows the slow chip from it.")
                .WithParameter(OpenApiParameterMetadata.Query("employee", "Employee ID or name", false))
                .WithParameter(OpenApiParameterMetadata.Query("duty", "Duty, for example Build or Judge", false))
                .WithResponse(200, OpenApiJson.For<StageSpeedReport>("Observed stage speed"))
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/captains/{id}/tools", async (ApiRequest req) =>
            {
                CaptainToolsQuery query = new CaptainToolsQuery();
                try
                {
                    query.ApplyToolQuerystring(key => QueryValueReader.Read(req.Query, key));
                }
                catch (ArgumentException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(ex) };
                }

                return await DescribeCaptainToolsAsync(req, authenticate, authz, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Describe captain tools")
                .WithDescription("Returns the runtime-visible tool sources (Servers, at most 256) and tool counts for the selected captain, with runtime-specific availability notes, and one page of its named tools (Tools: an EnumerationResult ordered by source kind, source, and name). Querystring: maxResults (1 to 1000, default 10), skip, continuationToken, sourceKind (McpServer, RuntimeBuiltIn, or Internal), refresh (true probes again; otherwise a snapshot from the last 60 seconds is reused so paging does not probe again).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithPaging()
                .WithParameter(OpenApiParameterMetadata.Query("sourceKind", "Only tools of this source kind: McpServer, RuntimeBuiltIn, or Internal", false))
                .WithParameter(OpenApiParameterMetadata.Query("refresh", "true to probe the runtime again instead of reusing the recent snapshot", false))
                .WithResponse(200, OpenApiJson.For<CaptainToolAccessResult>("Captain runtime tool availability and one page of tools"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/captains/{id}/tools/enumerate", async (ApiRequest req) =>
            {
                CaptainToolsQuery query;
                try
                {
                    string body = req.Http.Request.DataAsString;
                    query = String.IsNullOrWhiteSpace(body) ? new CaptainToolsQuery() : JsonSerializer.Deserialize<CaptainToolsQuery>(body, _jsonOptions) ?? new CaptainToolsQuery();
                    query.ApplyToolQuerystring(key => QueryValueReader.Read(req.Query, key));
                }
                catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid tools query: " + ex.Message };
                }

                return await DescribeCaptainToolsAsync(req, authenticate, authz, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Enumerate captain tools")
                .WithDescription("The POST twin of GET /api/v1/captains/{id}/tools: the query (CaptainToolsQuery: MaxResults 1 to 1000 default 10, Skip, ContinuationToken, SourceKind, Refresh) comes from the JSON body with querystring values applied on top.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<CaptainToolsQuery>("Tools paging and filter", false))
                .WithResponse(200, OpenApiJson.For<CaptainToolAccessResult>("Captain runtime tool availability and one page of tools"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Put<Captain>("/api/v1/captains/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Captain? existing = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }
                RemovedRequestNames.EnsureNone(req.Http.Request.DataAsString);
                Captain updated = JsonSerializer.Deserialize<Captain>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Captain.");
                // Only the fields the body carries change; an omitted field (for example AllowedDuties from a form
                // that does not edit duties) keeps its stored value. An explicit null still clears it.
                CaptainUpdateFieldPresence presence = CaptainUpdateFieldPresence.FromJson(req.Http.Request.DataAsString, _jsonOptions);
                updated = EntityUpdateMerger.MergeCaptain(existing, updated, presence);
                string? updateUsageError = await CaptainUsageCaptureValidator.ValidateAsync(_database, updated, _settings.HostedMode).ConfigureAwait(false);
                if (updateUsageError != null)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = updateUsageError };
                }
                Armada.Core.ApiSurface.RemovedNotice? updatedRemovedOption = RemovedMuxConfigDirectory.Refusal(updated);
                if (updatedRemovedOption != null)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = updatedRemovedOption.ToMessage(), Data = updatedRemovedOption };
                }
                try
                {
                    await RuntimeLoginBindingValidator.ValidateAsync(_database, updated, default, true).ConfigureAwait(false);
                }
                catch (RuntimeLoginMismatchException loginEx)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(loginEx), Data = loginEx.ToErrorDetail() };
                }
                bool usageConfigurationChanged = CaptainUsageCaptureValidator.ConfigurationChanged(existing, updated);
                // Live model validation runs only when the merged update changes Model, Runtime, or ModelEndpointId.
                CaptainModelValidationFailure? updateValidationError = null;
                if (AgentLifecycleHandler.ModelBindingChanged(existing, updated))
                    updateValidationError = await _agentLifecycle.Models.ValidateCaptainModelDetailedAsync(updated).ConfigureAwait(false);
                if (updateValidationError != null)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = updateValidationError.Message, Data = updateValidationError };
                }
                await DuplicateEntityGuard.EnsureCaptainNameAvailableAsync(_database, updated).ConfigureAwait(false);
                updated.MaxConcurrency = ConcurrencyClamp.CaptainLimit(updated.MaxConcurrency, _settings.Concurrency.MaxCaptainConcurrency);
                updated = await _database.Captains.UpdateAsync(updated, updateActive: presence.Has(nameof(Captain.Active)), updateConcurrency: presence.Has(nameof(Captain.MaxConcurrency))).ConfigureAwait(false);
                if (usageConfigurationChanged && OnUsageCaptureConfigurationChanged != null)
                    await OnUsageCaptureConfigurationChanged().ConfigureAwait(false);
                return (object)updated;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Update a captain")
                .WithDescription("Partially updates a captain: only the configuration fields present in the body change (an explicit null clears a field); omitted fields keep their stored values, including the usage capture fields. Custom usage capture requires a valid executable/argument command (400 otherwise, nothing stored). Operational fields (state, process, mission) are preserved.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<Captain>("Updated captain data", true))
                .WithResponse(200, OpenApiJson.For<Captain>("Updated captain"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A captain with that name already exists (Data: DuplicateEntityErrorDetail)"))
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/captains/{id}/unquarantine", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string uqId = req.Parameters["id"];
                Captain? uqCaptain = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(uqId).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, uqId).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, uqId).ConfigureAwait(false);
                if (uqCaptain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }

                if (uqCaptain.State != CaptainStateEnum.Quarantined)
                    return (object)new CaptainNotQuarantined { Status = "not_quarantined", CaptainId = uqCaptain.Id };

                uqCaptain.State = CaptainStateEnum.Idle;
                uqCaptain.QuarantineUntilUtc = null;
                uqCaptain.QuarantineReason = null;
                uqCaptain.LastUpdateUtc = DateTime.UtcNow;
                uqCaptain = await _database.Captains.UpdateAsync(uqCaptain).ConfigureAwait(false);
                return (object)uqCaptain;
            },
            api => api
                .WithResponse(200, OpenApiJson.ForEither<Captain, CaptainNotQuarantined>("The captain, or a note that it was not in quarantine"))
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithTag("Captains")
                .WithSummary("Lift a captain's quarantine")
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/captains/{id}/stop", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Captain? captain = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (captain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }

                if (captain.State == CaptainStateEnum.Planning)
                {
                    PlanningSession? planningSession = (await _database.PlanningSessions.EnumerateByCaptainAsync(captain.Id).ConfigureAwait(false))
                        .Where(s =>
                            s.Status == PlanningSessionStatusEnum.Active ||
                            s.Status == PlanningSessionStatusEnum.Responding ||
                            s.Status == PlanningSessionStatusEnum.Stopping)
                        .OrderByDescending(s => s.LastUpdateUtc)
                        .FirstOrDefault();

                    if (planningSession == null || _planningSessions == null)
                    {
                        req.Http.Response.StatusCode = 409;
                        return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Captain is currently reserved by a planning session, but Armada could not resolve that session for coordinated stop." };
                    }

                    PlanningSession stopped = await _planningSessions.StopAsync(planningSession).ConfigureAwait(false);
                    return new CaptainStopResult { Status = "stopped", PlanningSessionId = stopped.Id };
                }
                else if (captain.State == CaptainStateEnum.Refining)
                {
                    ObjectiveRefinementSession? refinementSession = (await _database.ObjectiveRefinementSessions.EnumerateByCaptainAsync(captain.Id).ConfigureAwait(false))
                        .Where(s =>
                            s.Status == ObjectiveRefinementSessionStatusEnum.Active ||
                            s.Status == ObjectiveRefinementSessionStatusEnum.Responding ||
                            s.Status == ObjectiveRefinementSessionStatusEnum.Stopping)
                        .OrderByDescending(s => s.LastUpdateUtc)
                        .FirstOrDefault();

                    if (refinementSession == null || _objectiveRefinementSessions == null)
                    {
                        req.Http.Response.StatusCode = 409;
                        return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Captain is currently reserved by an objective refinement session, but Armada could not resolve that session for coordinated stop." };
                    }

                    ObjectiveRefinementSession stopped = await _objectiveRefinementSessions.StopAsync(refinementSession).ConfigureAwait(false);
                    return new CaptainStopResult { Status = "stopped", ObjectiveRefinementSessionId = stopped.Id };
                }

                // Recall invokes the owner-aware lifecycle and requires its stop confirmation before releasing state.
                try { await _admiral.RecallCaptainAsync(id, new OperatorStopContext(OperatorStopContext.SourceRestStopCaptain, ctx.UserId)).ConfigureAwait(false); }
                catch (InvalidOperationException ex)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = ex.Message };
                }
                return new CaptainStopResult { Status = "stopped" };
            },
            api => api
                .WithResponse(200, OpenApiJson.For<CaptainStopResult>("The captain was stopped"))
                .WithTag("Captains")
                .WithSummary("Stop a captain")
                .WithDescription("Stops a running captain through its owning lifecycle and recalls it to idle only after confirmed exit. An unconfirmed stop returns Conflict and retains its assignment.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Conflicts with the current state"))
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/captains/stop-all", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                List<Exception> failures = new List<Exception>();
                if (ctx.IsAdmin)
                {
                    try { await _admiral.RecallAllAsync(new OperatorStopContext(OperatorStopContext.SourceRestStopAll, ctx.UserId)).ConfigureAwait(false); }
                    catch (Exception ex) { failures.Add(ex); }
                }
                else
                {
                    List<Captain> working = await _database.Captains.EnumerateByStateAsync(ctx.TenantId!, CaptainStateEnum.Working).ConfigureAwait(false);
                    foreach (Captain owned in working)
                    {
                        try { await _admiral.RecallCaptainAsync(owned.Id, new OperatorStopContext(OperatorStopContext.SourceRestStopAll, ctx.UserId)).ConfigureAwait(false); }
                        catch (Exception ex) { failures.Add(ex); }
                    }
                }

                if (_planningSessions != null)
                {
                    List<PlanningSession> planningSessions = await _database.PlanningSessions.EnumerateAsync().ConfigureAwait(false);
                    foreach (PlanningSession planningSession in planningSessions.Where(s =>
                        (ctx.IsAdmin || s.TenantId == ctx.TenantId) &&
                        (s.Status == PlanningSessionStatusEnum.Active ||
                        s.Status == PlanningSessionStatusEnum.Responding ||
                        s.Status == PlanningSessionStatusEnum.Stopping)))
                    {
                        try
                        {
                            await _planningSessions.StopAsync(planningSession).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            failures.Add(ex);
                        }
                    }
                }

                if (_objectiveRefinementSessions != null)
                {
                    List<ObjectiveRefinementSession> refinementSessions = await _database.ObjectiveRefinementSessions.EnumerateAsync().ConfigureAwait(false);
                    foreach (ObjectiveRefinementSession refinementSession in refinementSessions.Where(s =>
                        (ctx.IsAdmin || s.TenantId == ctx.TenantId) &&
                        (s.Status == ObjectiveRefinementSessionStatusEnum.Active ||
                        s.Status == ObjectiveRefinementSessionStatusEnum.Responding ||
                        s.Status == ObjectiveRefinementSessionStatusEnum.Stopping)))
                    {
                        try
                        {
                            await _objectiveRefinementSessions.StopAsync(refinementSession).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            failures.Add(ex);
                        }
                    }
                }

                if (failures.Count > 0)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict,
                        Message = "Some stops did not complete or confirm exit. Check the affected assignments and their owning hosts before retrying." };
                }
                return (object)new OperationStatus { Status = "all_stopped" };
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Stop all captains")
                .WithResponse(200, OpenApiJson.For<OperationStatus>("All accessible stops completed"))
                .WithDescription("Attempts coordinated captain/session stops globally for an admin or within the caller tenant for a tenant admin. Returns Conflict if any stop fails instead of reporting all_stopped; unconfirmed captain stops retain their assignments.")
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("One or more stops did not complete or confirm exit"))
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/captains/{id}/log", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Captain? captain = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (captain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }

                string pointerPath = Path.Combine(_settings.LogDirectory, "captains", id + ".current");
                string? logPath = null;

                if (File.Exists(pointerPath))
                {
                    string target = (await ReadFileSharedAsync(pointerPath).ConfigureAwait(false)).Trim();
                    if (File.Exists(target))
                        logPath = target;
                }

                if (logPath == null)
                    return (object)new CaptainLogPage { CaptainId = id, Log = "", Lines = 0, TotalLines = 0 };

                try
                {
                    string[] allLines = await ReadLinesSharedAsync(logPath).ConfigureAwait(false);
                    int totalLines = allLines.Length;

                    int offset = 0;
                    int lineCount = 50;

                    string? offsetParam = QueryValueReader.Read(req.Query, "offset");
                    if (!String.IsNullOrEmpty(offsetParam) && Int32.TryParse(offsetParam, out int parsedOffset))
                        offset = Math.Max(0, parsedOffset);

                    string? linesParam = QueryValueReader.Read(req.Query, "lines");
                    if (!String.IsNullOrEmpty(linesParam) && Int32.TryParse(linesParam, out int parsedLines))
                        lineCount = Math.Clamp(parsedLines, 1, Constants.MaxLogLinesPerRequest);

                    string[] slice = allLines.Skip(offset).Take(lineCount).ToArray();

                    // ?formatted=true applies the readable formatter: resolves tool names out of runtime
                    // JSONL, redacts secret-shaped values, truncates oversized payloads, and drops noise.
                    bool formatted = String.Equals(QueryValueReader.Read(req.Query, "formatted"), "true", StringComparison.OrdinalIgnoreCase);
                    if (formatted)
                    {
                        List<string> formattedLines = new List<string>();
                        List<CaptainLogEntry> entries = new List<CaptainLogEntry>();
                        foreach (string raw in slice)
                        {
                            Armada.Core.Services.FormattedLogLine fl = Armada.Core.Services.RuntimeLogFormatter.Format(raw, captain.Runtime);
                            if (fl.Dropped) continue;
                            formattedLines.Add(fl.Text);
                            entries.Add(new CaptainLogEntry { Text = fl.Text, IsToolCall = fl.IsToolCall, ToolName = fl.ToolName, Redacted = fl.Redacted, Truncated = fl.Truncated });
                        }
                        // Log preserves the joined text for existing consumers; Entries carries structured
                        // lines (tool name, redaction/truncation flags) so the dashboard can render chips.
                        return (object)new CaptainLogPage { CaptainId = id, Log = String.Join("\n", formattedLines), Entries = entries, Lines = formattedLines.Count, TotalLines = totalLines };
                    }

                    string log = String.Join("\n", slice);
                    return (object)new CaptainLogPage { CaptainId = id, Log = log, Lines = slice.Length, TotalLines = totalLines };
                }
                catch (IOException)
                {
                    return (object)new CaptainLogPage { CaptainId = id, Log = "", Lines = 0, TotalLines = 0 };
                }
            },
            api => api
                .WithResponse(200, OpenApiJson.For<CaptainLogPage>("One page of the log"))
                .WithTag("Captains")
                .WithSummary("Get current log for a captain")
                .WithDescription("Returns the current session log for a captain, resolved via the .current pointer file. Supports pagination via ?lines=N (default 50) and ?offset=N.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Delete("/api/v1/captains/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Captain? captain = ctx.IsAdmin
                    ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                    : ctx.IsTenantAdmin
                        ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                        : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                if (captain == null) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" }; }

                // Block deletion of working captains
                if (captain.State == CaptainStateEnum.Working || captain.State == CaptainStateEnum.Planning || captain.State == CaptainStateEnum.Refining || captain.State == CaptainStateEnum.Analyzing)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Cannot delete captain while state is Working, Planning, Refining, or Analyzing. Stop the captain first." };
                }

                // Block deletion if captain has active missions
                List<Mission> captainMissions = ctx.IsAdmin
                    ? await _database.Missions.EnumerateByCaptainAsync(id).ConfigureAwait(false)
                    : await _database.Missions.EnumerateByCaptainAsync(ctx.TenantId!, id).ConfigureAwait(false);
                List<Mission> activeCaptainMissions = captainMissions.Where(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress).ToList();
                if (activeCaptainMissions.Count > 0)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Cannot delete captain with " + activeCaptainMissions.Count + " active mission(s) in Assigned or InProgress status. Cancel or complete them first." };
                }

                if (ctx.IsAdmin)
                    await _database.Captains.DeleteAsync(id).ConfigureAwait(false);
                else if (ctx.IsTenantAdmin)
                    await _database.Captains.DeleteAsync(ctx.TenantId!, id).ConfigureAwait(false);
                else
                    await _database.Captains.DeleteAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);

                // Remove dependents (telemetry events + planning sessions) that referenced this captain.
                await CascadeCleanup.RemoveDependentsForCaptainAsync(_database, id).ConfigureAwait(false);

                req.Http.Response.StatusCode = 204;
                return null;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Delete a captain")
                .WithDescription("Deletes a captain. Blocked if captain is Working or has active missions.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Captain cannot be deleted while active"))
                .WithSecurity("ApiKey"));

            app.Post<DeleteMultipleRequest>("/api/v1/captains/delete/multiple", async (ApiRequest req) =>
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
                try
                {
                    CollectionLimits.RequireRequestItems(body.Ids, "Ids");
                }
                catch (CollectionLimitExceededException ex)
                {
                    return RouteErrorMapper.LimitExceeded(req, ex);
                }

                DeleteMultipleResult result = new DeleteMultipleResult();
                foreach (string id in body.Ids)
                {
                    if (String.IsNullOrEmpty(id))
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                        continue;
                    }
                    Captain? captain = ctx.IsAdmin
                        ? await _database.Captains.ReadAsync(id).ConfigureAwait(false)
                        : ctx.IsTenantAdmin
                            ? await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false)
                            : await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                    if (captain == null)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                        continue;
                    }
                    if (captain.State == CaptainStateEnum.Working || captain.State == CaptainStateEnum.Planning || captain.State == CaptainStateEnum.Refining || captain.State == CaptainStateEnum.Analyzing)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete captain while state is Working, Planning, Refining, or Analyzing. Stop the captain first."));
                        continue;
                    }
                    List<Mission> captainMissions = ctx.IsAdmin
                        ? await _database.Missions.EnumerateByCaptainAsync(id).ConfigureAwait(false)
                        : await _database.Missions.EnumerateByCaptainAsync(ctx.TenantId!, id).ConfigureAwait(false);
                    List<Mission> activeCaptainMissions = captainMissions.Where(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress).ToList();
                    if (activeCaptainMissions.Count > 0)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete captain with " + activeCaptainMissions.Count + " active mission(s). Cancel or complete them first."));
                        continue;
                    }
                    if (ctx.IsAdmin)
                        await _database.Captains.DeleteAsync(id).ConfigureAwait(false);
                    else if (ctx.IsTenantAdmin)
                        await _database.Captains.DeleteAsync(ctx.TenantId!, id).ConfigureAwait(false);
                    else
                        await _database.Captains.DeleteAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
                    result.Deleted++;
                }

                await _emitEvent("captain.batch_deleted", "Batch deleted " + result.Deleted + " captains",
                    "captain", null, null, null, null, null).ConfigureAwait(false);

                result.ResolveStatus();
                return (object)result;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Batch delete multiple captains")
                .WithDescription("Permanently deletes multiple captains from the database by ID. Captains that are Working or have active missions are skipped. Ids may hold at most 1000 entries (400 with Data.Code CollectionLimitExceeded otherwise), which also bounds Skipped. Returns a summary of deleted and skipped entries. This cannot be undone.")
                .WithRequestBody(OpenApiJson.BodyFor<DeleteMultipleRequest>("List of captain IDs to delete"))
                .WithResponse(200, OpenApiJson.For<DeleteMultipleResult>("Delete result summary"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithSecurity("ApiKey"));
        }

        private static bool TryReadDuty(ApiRequest req, out DutyEnum? duty)
        {
            string? value = QueryValueReader.Read(req.Query, "duty");
            duty = null;
            if (String.IsNullOrWhiteSpace(value)) return true;
            if (!EnumNames.TryParse(value.Trim(), true, out DutyEnum parsed)) return false;
            duty = parsed;
            return true;
        }

        private static ApiErrorResponse InvalidDuty(ApiRequest req)
        {
            req.Http.Response.StatusCode = 400;
            return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "duty must be one of " + String.Join(", ", Enum.GetNames<DutyEnum>()) + "." };
        }

        private StageSpeedService Speeds()
        {
            return StageSpeeds ??= new StageSpeedService(_database, _settings);
        }
    }
}
