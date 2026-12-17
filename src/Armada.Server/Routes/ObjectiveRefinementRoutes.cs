namespace Armada.Server.Routes
{
    using System.Text.Json;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// REST API routes for captain-backed objective refinement sessions.
    /// </summary>
    public class ObjectiveRefinementRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly ObjectiveRefinementCoordinator _refinementSessions;
        private readonly ObjectiveService _objectives;
        private readonly JsonSerializerOptions _jsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ObjectiveRefinementRoutes(
            DatabaseDriver database,
            ObjectiveRefinementCoordinator refinementSessions,
            ObjectiveService objectives,
            JsonSerializerOptions jsonOptions)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _refinementSessions = refinementSessions ?? throw new ArgumentNullException(nameof(refinementSessions));
            _objectives = objectives ?? throw new ArgumentNullException(nameof(objectives));
            _jsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        public void Register(
            Webserver app,
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            app.Post("/api/v1/objectives/{id}/refinement-sessions/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }
                Objective? objective = await _objectives.ReadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (objective == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective not found" };
                }

                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                return await EnumerateSessionsByObjectiveAsync(ctx, objective.Id, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Enumerate refinement sessions for a objective")
                .WithDescription("One page of the refinement sessions of one objective, paged in the database: most recently updated first (CreatedDescending, the default) or least recently updated first (CreatedAscending), id as the tie-break. Filters: status, captainId, vesselId, createdAfter, createdBefore; a global admin may narrow with tenantId and userId, a tenant admin with userId. Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective ID (obj_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and filters", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ObjectiveRefinementSession>>("One page"))
                .WithSecurity("ApiKey"));

            app.Post<ObjectiveRefinementSessionCreateRequest>("/api/v1/objectives/{id}/refinement-sessions", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                Objective? objective = await _objectives.ReadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (objective == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective not found" };
                }

                ObjectiveRefinementSessionCreateRequest request = JsonSerializer.Deserialize<ObjectiveRefinementSessionCreateRequest>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as ObjectiveRefinementSessionCreateRequest.");
                if (String.IsNullOrWhiteSpace(request.CaptainId))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "CaptainId is required." };
                }

                try
                {
                    Captain? captain = await ReadCaptainForContextAsync(ctx, request.CaptainId).ConfigureAwait(false);
                    if (captain == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" };
                    }

                    Vessel? vessel = null;
                    string? vesselId = !String.IsNullOrWhiteSpace(request.VesselId)
                        ? request.VesselId
                        : objective.VesselIds.FirstOrDefault();
                    if (!String.IsNullOrWhiteSpace(vesselId))
                    {
                        vessel = await ReadVesselForContextAsync(ctx, vesselId).ConfigureAwait(false);
                        if (vessel == null)
                        {
                            req.Http.Response.StatusCode = 404;
                            return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" };
                        }
                    }

                    ObjectiveRefinementSession session = await _refinementSessions
                        .CreateAsync(ctx.TenantId, ctx.UserId, objective, captain, vessel, request)
                        .ConfigureAwait(false);
                    await _objectives.LinkRefinementSessionAsync(ctx, objective.Id, session.Id).ConfigureAwait(false);

                    req.Http.Response.StatusCode = 201;
                    return await BuildDetailResponseAsync(session, ctx).ConfigureAwait(false);
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Create an objective refinement session")
                .WithDescription("Creates a refinement session for an objective using an explicitly selected captain.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective ID (obj_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ObjectiveRefinementSessionCreateRequest>("Objective refinement session request", true))
                .WithResponse(201, OpenApiJson.For<ObjectiveRefinementSessionDetail>("Created objective refinement session detail"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/backlog/{id}/refinement-sessions/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }
                Objective? objective = await _objectives.ReadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (objective == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective not found" };
                }

                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                return await EnumerateSessionsByObjectiveAsync(ctx, objective.Id, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Backlog")
                .WithSummary("Enumerate refinement sessions for a backlog item")
                .WithDescription("One page of the refinement sessions of one backlog item, paged in the database: most recently updated first (CreatedDescending, the default) or least recently updated first (CreatedAscending), id as the tie-break. Filters: status, captainId, vesselId, createdAfter, createdBefore; a global admin may narrow with tenantId and userId, a tenant admin with userId. Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective ID (obj_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and filters", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ObjectiveRefinementSession>>("One page"))
                .WithSecurity("ApiKey"));

            app.Post<ObjectiveRefinementSessionCreateRequest>("/api/v1/backlog/{id}/refinement-sessions", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                Objective? objective = await _objectives.ReadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (objective == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Backlog item not found" };
                }

                ObjectiveRefinementSessionCreateRequest request = JsonSerializer.Deserialize<ObjectiveRefinementSessionCreateRequest>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as ObjectiveRefinementSessionCreateRequest.");
                if (String.IsNullOrWhiteSpace(request.CaptainId))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "CaptainId is required." };
                }

                try
                {
                    Captain? captain = await ReadCaptainForContextAsync(ctx, request.CaptainId).ConfigureAwait(false);
                    if (captain == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Captain not found" };
                    }

                    Vessel? vessel = null;
                    string? vesselId = !String.IsNullOrWhiteSpace(request.VesselId)
                        ? request.VesselId
                        : objective.VesselIds.FirstOrDefault();
                    if (!String.IsNullOrWhiteSpace(vesselId))
                    {
                        vessel = await ReadVesselForContextAsync(ctx, vesselId).ConfigureAwait(false);
                        if (vessel == null)
                        {
                            req.Http.Response.StatusCode = 404;
                            return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Vessel not found" };
                        }
                    }

                    ObjectiveRefinementSession session = await _refinementSessions
                        .CreateAsync(ctx.TenantId, ctx.UserId, objective, captain, vessel, request)
                        .ConfigureAwait(false);
                    await _objectives.LinkRefinementSessionAsync(ctx, objective.Id, session.Id).ConfigureAwait(false);

                    req.Http.Response.StatusCode = 201;
                    return await BuildDetailResponseAsync(session, ctx).ConfigureAwait(false);
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Create a backlog refinement session")
                .WithDescription("Creates a refinement session for a backlog item using an explicitly selected captain.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Backlog item ID (obj_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ObjectiveRefinementSessionCreateRequest>("Backlog refinement session request", true))
                .WithResponse(201, OpenApiJson.For<ObjectiveRefinementSessionDetail>("Created backlog refinement session detail"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/objective-refinement-sessions/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                try
                {
                    ObjectiveRefinementSession? session = await ReadSessionForContextAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                    if (session == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective refinement session not found" };
                    }

                    return await BuildDetailResponseAsync(session, ctx).ConfigureAwait(false);
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Get an objective refinement session")
                .WithDescription("Returns an objective refinement session with its captain, vessel, and objective, and the transcript's MessageCount. The transcript itself is read with POST /api/v1/objective-refinement-sessions/{id}/messages/enumerate.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective refinement session ID (ors_ prefix)"))
                .WithResponse(200, OpenApiJson.For<ObjectiveRefinementSessionDetail>("Objective refinement session detail"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/objective-refinement-sessions/{id}/messages/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                ObjectiveRefinementSession? session = await ReadSessionForContextAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (session == null)
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective refinement session not found" };
                }

                return await _database.ObjectiveRefinementMessages.EnumeratePageBySessionAsync(session.Id, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Enumerate an objective refinement session's transcript")
                .WithDescription("One page of the session's messages, paged in the database: newest first (CreatedDescending, the default) or oldest first (CreatedAscending), by sequence with the id as the tie-break. TotalRecords is the transcript length. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, order).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective refinement session ID (ors_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and order", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ObjectiveRefinementMessage>>("One page of messages"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithSecurity("ApiKey"));

            app.Post<ObjectiveRefinementMessageRequest>("/api/v1/objective-refinement-sessions/{id}/messages", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                ObjectiveRefinementMessageRequest request = JsonSerializer.Deserialize<ObjectiveRefinementMessageRequest>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as ObjectiveRefinementMessageRequest.");
                if (String.IsNullOrWhiteSpace(request.Content))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Content is required." };
                }

                try
                {
                    ObjectiveRefinementSession? session = await ReadSessionForContextAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                    if (session == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective refinement session not found" };
                    }

                    await _refinementSessions.SendMessageAsync(session, request.Content).ConfigureAwait(false);
                    return await BuildDetailResponseAsync(session, ctx).ConfigureAwait(false);
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Send an objective refinement message")
                .WithDescription("Appends a user message to the refinement transcript and launches the next refinement turn.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective refinement session ID (ors_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ObjectiveRefinementMessageRequest>("Objective refinement message request", true))
                .WithResponse(200, OpenApiJson.For<ObjectiveRefinementSessionDetail>("Updated objective refinement session detail"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));

            app.Post<ObjectiveRefinementSummaryRequest>("/api/v1/objective-refinement-sessions/{id}/summarize", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                ObjectiveRefinementSummaryRequest request = ReadOptionalBody<ObjectiveRefinementSummaryRequest>(req.Http.Request.DataAsString);

                try
                {
                    ObjectiveRefinementSession? session = await ReadSessionForContextAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                    if (session == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective refinement session not found" };
                    }

                    return await _refinementSessions.SummarizeAsync(session, request).ConfigureAwait(false);
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Summarize an objective refinement session")
                .WithDescription("Generates a structured objective summary from a selected or inferred assistant refinement message.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective refinement session ID (ors_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ObjectiveRefinementSummaryRequest>("Objective refinement summary request", false))
                .WithResponse(200, OpenApiJson.For<ObjectiveRefinementSummaryResponse>("Objective refinement summary"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));

            app.Post<ObjectiveRefinementApplyRequest>("/api/v1/objective-refinement-sessions/{id}/apply", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                ObjectiveRefinementApplyRequest request = ReadOptionalBody<ObjectiveRefinementApplyRequest>(req.Http.Request.DataAsString);

                try
                {
                    ObjectiveRefinementSession? session = await ReadSessionForContextAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                    if (session == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective refinement session not found" };
                    }

                    Objective? objective = await _objectives.ReadAsync(ctx, session.ObjectiveId).ConfigureAwait(false);
                    if (objective == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective not found" };
                    }

                    ObjectiveRefinementApplyOutcome result = await _refinementSessions
                        .ApplyAsync(ctx, objective, session, request, _objectives)
                        .ConfigureAwait(false);

                    return new ObjectiveRefinementApplyResponse
                    {
                        Summary = result.Summary,
                        Objective = result.Objective,
                        Session = await _database.ObjectiveRefinementSessions.ReadAsync(session.Id).ConfigureAwait(false)
                    };
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Apply an objective refinement summary")
                .WithDescription("Summarizes the refinement transcript and applies the resulting summary back to the linked objective.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective refinement session ID (ors_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ObjectiveRefinementApplyRequest>("Objective refinement apply request", false))
                .WithResponse(200, OpenApiJson.For<ObjectiveRefinementApplyResponse>("Objective refinement apply response"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/objective-refinement-sessions/{id}/stop", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                try
                {
                    ObjectiveRefinementSession? session = await ReadSessionForContextAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                    if (session == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective refinement session not found" };
                    }

                    ObjectiveRefinementSession stopping = await _refinementSessions.RequestStopAsync(session).ConfigureAwait(false);
                    return await BuildDetailResponseAsync(stopping, ctx).ConfigureAwait(false);
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Stop an objective refinement session")
                .WithDescription("Stops an active refinement session and releases the selected captain.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective refinement session ID (ors_ prefix)"))
                .WithResponse(200, OpenApiJson.For<ObjectiveRefinementSessionDetail>("Stopped objective refinement session detail"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));

            app.Delete("/api/v1/objective-refinement-sessions/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                try
                {
                    ObjectiveRefinementSession? session = await ReadSessionForContextAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                    if (session == null)
                    {
                        req.Http.Response.StatusCode = 404;
                        return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Objective refinement session not found" };
                    }

                    await _refinementSessions.DeleteAsync(session).ConfigureAwait(false);
                    await _objectives.UnlinkRefinementSessionAsync(ctx, session.ObjectiveId, session.Id).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 204;
                    return null!;
                }
                catch (NotSupportedException ex)
                {
                    req.Http.Response.StatusCode = 501;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, ex.Message);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            },
            api => api
                .WithTag("Objectives")
                .WithSummary("Delete an objective refinement session")
                .WithDescription("Deletes an objective refinement session and its transcript. Active sessions are stopped first.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Objective refinement session ID (ors_ prefix)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("Not supported for the captain's runtime (Error NotImplemented)"))
                .WithSecurity("ApiKey"));
        }

        private async Task<EnumerationResult<ObjectiveRefinementSession>> EnumerateSessionsByObjectiveAsync(AuthContext ctx, string objectiveId, EnumerationQuery query)
        {
            if (ctx.IsAdmin)
                return await _database.ObjectiveRefinementSessions.EnumeratePageByObjectiveAsync(objectiveId, query.TenantId, query.UserId, query).ConfigureAwait(false);
            if (ctx.IsTenantAdmin)
                return await _database.ObjectiveRefinementSessions.EnumeratePageByObjectiveAsync(objectiveId, ctx.TenantId!, query.UserId, query).ConfigureAwait(false);
            return await _database.ObjectiveRefinementSessions.EnumeratePageByObjectiveAsync(objectiveId, ctx.TenantId!, ctx.UserId!, query).ConfigureAwait(false);
        }

        private async Task<ObjectiveRefinementSession?> ReadSessionForContextAsync(AuthContext ctx, string id)
        {
            if (ctx.IsAdmin)
                return await _database.ObjectiveRefinementSessions.ReadAsync(id).ConfigureAwait(false);
            if (ctx.IsTenantAdmin)
                return await _database.ObjectiveRefinementSessions.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false);
            return await _database.ObjectiveRefinementSessions.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
        }

        private async Task<Captain?> ReadCaptainForContextAsync(AuthContext ctx, string id)
        {
            if (ctx.IsAdmin)
                return await _database.Captains.ReadAsync(id).ConfigureAwait(false);
            if (ctx.IsTenantAdmin)
                return await _database.Captains.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false);
            return await _database.Captains.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
        }

        private async Task<Vessel?> ReadVesselForContextAsync(AuthContext ctx, string id)
        {
            if (ctx.IsAdmin)
                return await _database.Vessels.ReadAsync(id).ConfigureAwait(false);
            if (ctx.IsTenantAdmin)
                return await _database.Vessels.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false);
            return await _database.Vessels.ReadAsync(ctx.TenantId!, ctx.UserId!, id).ConfigureAwait(false);
        }

        private async Task<ObjectiveRefinementSessionDetail> BuildDetailResponseAsync(ObjectiveRefinementSession session, AuthContext ctx)
        {
            ObjectiveRefinementSession? refreshed = await ReadSessionForContextAsync(ctx, session.Id).ConfigureAwait(false);
            if (refreshed == null)
                throw new KeyNotFoundException("Objective refinement session not found: " + session.Id);

            long messageCount = await _database.ObjectiveRefinementMessages.CountBySessionAsync(refreshed.Id).ConfigureAwait(false);
            Captain? captain = await ReadCaptainForContextAsync(ctx, refreshed.CaptainId).ConfigureAwait(false);
            Vessel? vessel = !String.IsNullOrWhiteSpace(refreshed.VesselId)
                ? await ReadVesselForContextAsync(ctx, refreshed.VesselId!).ConfigureAwait(false)
                : null;
            Objective? objective = await _objectives.ReadAsync(ctx, refreshed.ObjectiveId).ConfigureAwait(false);

            return new ObjectiveRefinementSessionDetail
            {
                Session = refreshed,
                MessageCount = messageCount,
                Captain = captain,
                Vessel = vessel,
                Objective = objective
            };
        }

        private T ReadOptionalBody<T>(string? body)
            where T : new()
        {
            if (String.IsNullOrWhiteSpace(body))
                return new T();

                return JsonSerializer.Deserialize<T>(body, _jsonOptions) ?? new T();
        }
    }
}
