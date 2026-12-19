namespace Armada.Server.Routes
{
    using System;
    using System.Diagnostics;
    using System.Linq;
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
    using Armada.Core.Services.Routing;

    /// <summary>
    /// REST API routes for pipeline management.
    /// </summary>
    public class PipelineRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly JsonSerializerOptions _jsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        public PipelineRoutes(
            DatabaseDriver database,
            JsonSerializerOptions jsonOptions)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _jsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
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
            // List all pipelines
            app.Get("/api/v1/pipelines", async (ApiRequest req) =>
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
                EnumerationResult<Pipeline> result = ctx.IsAdmin
                    ? await _database.Pipelines.EnumerateAsync(query).ConfigureAwait(false)
                    : await _database.Pipelines.EnumerateVisibleAsync(ctx.TenantId!, ctx.IsTenantAdmin ? null : ctx.UserId, query).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Pipelines")
                .WithSummary("List all pipelines")
                .WithDescription("Returns all pipelines including their stages with optional querystring filtering.")
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Pipeline>>("Paginated pipeline list")));

            // Enumerate pipelines
            app.Post<EnumerationQuery>("/api/v1/pipelines/enumerate", async (ApiRequest req) =>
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
                EnumerationResult<Pipeline> result = ctx.IsAdmin
                    ? await _database.Pipelines.EnumerateAsync(query).ConfigureAwait(false)
                    : await _database.Pipelines.EnumerateVisibleAsync(ctx.TenantId!, ctx.IsTenantAdmin ? null : ctx.UserId, query).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Pipelines")
                .WithSummary("Enumerate pipelines")
                .WithDescription("Paginated enumeration of pipelines with optional filtering and sorting.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Enumeration query", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Pipeline>>("Paginated pipelines visible to the caller")));

            // Get pipeline by name
            app.Get("/api/v1/pipelines/{name}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string name = RouteParameters.Get(req, "name");
                Pipeline? pipeline = await _database.Pipelines.ReadByNameAsync(name).ConfigureAwait(false);
                if (pipeline == null || !ScopedVisibility.CanView(ctx, pipeline.Scope, pipeline.TenantId, pipeline.UserId)) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Pipeline not found" }; }
                return (object)pipeline;
            },
            api => api
                .WithTag("Pipelines")
                .WithSummary("Get a pipeline by name")
                .WithDescription("Returns a single pipeline by its unique name, including its stages.")
                .WithParameter(OpenApiParameterMetadata.Path("name", "Pipeline name (e.g. WorkerOnly, FullPipeline)"))
                .WithResponse(200, OpenApiJson.For<Pipeline>("Pipeline details with stages"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            // Create pipeline
            app.Post<Pipeline>("/api/v1/pipelines", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                RemovedRequestNames.EnsureNone(req.Http.Request.DataAsString);
                Pipeline pipeline = JsonSerializer.Deserialize<Pipeline>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Pipeline.");
                pipeline.TenantId = ctx.TenantId;
                pipeline.UserId = ctx.UserId;
                pipeline.IsComposed = false; // Only compose sets these.
                pipeline.ComposedByEmployeeId = null;
                pipeline.ComposedForVoyageId = null;
                pipeline.Scope = ScopedVisibility.ResolveCreateScope(ctx, pipeline.Scope);
                pipeline.JudgeStrength ??= JudgeStrengthPolicyEnum.Wait; // RS-8.7: new pipelines get the Judge strength rule.
                CollectionBounds.Validate(pipeline);
                string? createTargetError = await new CaptainReferenceValidator(_database).CheckStagesAsync(ctx.IsAdmin ? null : ctx.TenantId, pipeline.Stages).ConfigureAwait(false);
                if (createTargetError != null) { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = createTargetError }; }
                await PipelineStageEmployees.BindAsync(_database, pipeline, pipeline.Stages).ConfigureAwait(false);
                await DuplicateEntityGuard.EnsurePipelineNameAvailableAsync(_database, pipeline).ConfigureAwait(false);
                pipeline = await _database.Pipelines.CreateAsync(pipeline).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return pipeline;
            },
            api => api
                .WithTag("Pipelines")
                .WithSummary("Create a pipeline")
                .WithDescription("Creates a new pipeline with stages defining the employee workflow. A stage may carry a CaptainTarget (1.6.0: a captain, a login or a runtime with optional Model, Strategy and Strict); an invalid target is 400.")
                .WithRequestBody(OpenApiJson.BodyFor<Pipeline>("Pipeline data (Name, Description, Stages array)", true))
                .WithResponse(201, OpenApiJson.For<Pipeline>("Created pipeline"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A pipeline with that name already exists (Data: DuplicateEntityErrorDetail)")));

            // Update pipeline by name
            app.Put<Pipeline>("/api/v1/pipelines/{name}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string name = RouteParameters.Get(req, "name");
                Pipeline? existing = await _database.Pipelines.ReadByNameAsync(name).ConfigureAwait(false);
                if (existing == null || !ScopedVisibility.CanView(ctx, existing.Scope, existing.TenantId, existing.UserId)) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Pipeline not found" }; }
                if (!ScopedVisibility.CanEdit(ctx, existing.Scope, existing.TenantId, existing.UserId)) { req.Http.Response.StatusCode = 403; return new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "You may only modify your own pipelines; a tenant-wide pipeline requires a tenant admin." }; }
                RemovedRequestNames.EnsureNone(req.Http.Request.DataAsString);
                Pipeline body = JsonSerializer.Deserialize<Pipeline>(req.Http.Request.DataAsString, _jsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Pipeline.");
                if (body.Description != null) existing.Description = body.Description;
                string? updateTargetError = await new CaptainReferenceValidator(_database).CheckStagesAsync(ctx.IsAdmin ? null : ctx.TenantId, body.Stages).ConfigureAwait(false);
                if (updateTargetError != null) { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = updateTargetError }; }
                PipelineStagesPresence? sent = JsonSerializer.Deserialize<PipelineStagesPresence>(req.Http.Request.DataAsString, _jsonOptions);
                if (body.Stages != null && body.Stages.Count > 0)
                {
                    // A stage member the caller omitted (description, target, review settings) keeps its stored value.
                    PipelineStageMerge.PreserveOmitted(existing.Stages, body.Stages, sent?.Stages);
                    await PipelineStageEmployees.BindAsync(_database, existing, body.Stages).ConfigureAwait(false);
                    existing.Stages = body.Stages;
                }
                if (body.JudgeStrength.HasValue) existing.JudgeStrength = body.JudgeStrength;
                // R17-5.2: an explicit null clears the slice cap (the size probe decides); an omitted member keeps it.
                if (sent != null && sent.MaxArchitectSlicesSent) existing.MaxArchitectSlices = body.MaxArchitectSlices;
                // R17-5.14: the same for the parallel slice limit (null uses the server's MaxParallelSlices).
                if (sent != null && sent.MaxParallelSlicesSent) existing.MaxParallelSlices = body.MaxParallelSlices;
                if (ctx.IsAdmin || ctx.IsTenantAdmin) existing.Scope = body.Scope;
                // AG-6.6: a person who updates a composed pipeline saves it into the catalog, under the name sent when it has one.
                if (PipelineComposer.SaveIntoCatalog(ctx, existing, body.Name == new Pipeline().Name ? null : body.Name))
                    await DuplicateEntityGuard.EnsurePipelineNameAvailableAsync(_database, existing).ConfigureAwait(false);
                existing.LastUpdateUtc = DateTime.UtcNow;
                CollectionBounds.Validate(existing);
                Pipeline updated = await _database.Pipelines.UpdateAsync(existing).ConfigureAwait(false);
                return (object)updated;
            },
            api => api
                .WithTag("Pipelines")
                .WithSummary("Update a pipeline")
                .WithDescription("Updates an existing pipeline by name. Updating a composed pipeline as a person saves it into the catalog, renamed when Name is sent. MaxArchitectSlices (R17-5.2) is changed only when sent: null clears it so the size probe decides, 0 is unlimited, 1 to 50 caps the Architect. MaxParallelSlices (R17-5.14) is the same: null uses the server's MaxParallelSlices, 0 is no slice limit, 1 to 20 limits how many disjoint slices run at once. Replaces stages if provided, keeping each stage member the caller omitted (Duty, Description, CaptainTarget, IsOptional, RequiresReview, ReviewDenyAction) from the stored stage matched by Id, Order or position with the same employee; an explicit null CaptainTarget clears it. Each stage may carry a CaptainTarget, and an invalid target is 400.")
                .WithParameter(OpenApiParameterMetadata.Path("name", "Pipeline name (e.g. WorkerOnly, FullPipeline)"))
                .WithRequestBody(OpenApiJson.BodyFor<Pipeline>("Updated pipeline data", true))
                .WithResponse(200, OpenApiJson.For<Pipeline>("Updated pipeline"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            // Delete pipeline by name
            app.Delete("/api/v1/pipelines/{name}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string name = RouteParameters.Get(req, "name");
                Pipeline? existing = await _database.Pipelines.ReadByNameAsync(name).ConfigureAwait(false);
                if (existing == null || !ScopedVisibility.CanView(ctx, existing.Scope, existing.TenantId, existing.UserId)) { req.Http.Response.StatusCode = 404; return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Pipeline not found" }; }
                if (!ScopedVisibility.CanEdit(ctx, existing.Scope, existing.TenantId, existing.UserId)) { req.Http.Response.StatusCode = 403; return new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "You may only delete your own pipelines; a tenant-wide pipeline requires a tenant admin." }; }
                if (existing.IsBuiltIn) { req.Http.Response.StatusCode = 400; return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Built-in pipelines cannot be deleted" }; }
                ObjectiveService objectives = new ObjectiveService(_database);
                await objectives.ClearSuggestedPipelineAsync(existing.Id).ConfigureAwait(false);
                await _database.Pipelines.DeleteAsync(existing.Id).ConfigureAwait(false);
                req.Http.Response.StatusCode = 204;
                return null;
            },
            api => api
                .WithTag("Pipelines")
                .WithSummary("Delete a pipeline")
                .WithDescription("Deletes a pipeline by name. Built-in pipelines cannot be deleted.")
                .WithParameter(OpenApiParameterMetadata.Path("name", "Pipeline name (e.g. WorkerOnly, FullPipeline)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }
    }
}
